using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LabelStudio.Application.Abstractions;
using LabelStudio.Domain.Models;
using LabelStudio.Domain.Services;
using LabelStudio.Presentation.Common;

namespace LabelStudio.Presentation.Controls
{
    public sealed class DesignSurface : FrameworkElement, IDesignCanvas
    {
        public static readonly DependencyProperty TemplateProperty = DependencyProperty.Register(
            nameof(Template), typeof(LabelTemplate), typeof(DesignSurface),
            new FrameworkPropertyMetadata(null, OnTemplateChanged));

        public static readonly DependencyProperty PreviewDataProperty = DependencyProperty.Register(
            nameof(PreviewData), typeof(IReadOnlyDictionary<string, string>), typeof(DesignSurface),
            new FrameworkPropertyMetadata(null, (d, e) => ((DesignSurface)d).InvalidateVisual()));

        public static readonly DependencyProperty SelectionProperty = DependencyProperty.Register(
            nameof(Selection), typeof(ObservableCollection<LabelElement>), typeof(DesignSurface),
            new FrameworkPropertyMetadata(null, OnSelectionChanged));

        public static readonly DependencyProperty ZoomPercentProperty = DependencyProperty.Register(
            nameof(ZoomPercent), typeof(double), typeof(DesignSurface),
            new FrameworkPropertyMetadata(100.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnZoomChanged));

        public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(
            nameof(IsReadOnly), typeof(bool), typeof(DesignSurface), new PropertyMetadata(false));

        public static readonly DependencyProperty BarcodeFactoryProperty = DependencyProperty.Register(
            nameof(BarcodeFactory), typeof(IBarcodeImageFactory), typeof(DesignSurface),
            new PropertyMetadata(null, OnBarcodeFactoryChanged));

        private static readonly Color FallbackBackground = Color.FromRgb(31, 41, 55);
        private static readonly Color FallbackPaper = Colors.White;
        private static readonly Color FallbackGrid = Color.FromRgb(232, 232, 232);
        private static readonly Color FallbackSelection = Color.FromRgb(14, 165, 233);

        private readonly Dictionary<string, BitmapImage> _barcodeCache = new Dictionary<string, BitmapImage>();
        private readonly Dictionary<string, BitmapImage> _imageCache = new Dictionary<string, BitmapImage>();
        private readonly Dictionary<LabelElement, RectMm> _dragOrigins = new Dictionary<LabelElement, RectMm>();
        private LabelTemplate _subscribedTemplate;
        private ObservableCollection<LabelElement> _subscribedSelection;
        private double _offsetX;
        private double _offsetY;
        private bool _autoCenter = true;
        private DragMode _mode;
        private Point _dragStartMm;
        private Point _panStart;
        private LabelElement _resizing;

        public DesignSurface()
        {
            Focusable = true;
            ClipToBounds = true;
            SnapsToDevicePixels = true;
            Loaded += (sender, args) =>
            {
                if (Template != null && Template.Canvas.AutoFitOnOpen) FitToWindow();
            };
        }

        public LabelTemplate Template { get => (LabelTemplate)GetValue(TemplateProperty); set => SetValue(TemplateProperty, value); }
        public IReadOnlyDictionary<string, string> PreviewData { get => (IReadOnlyDictionary<string, string>)GetValue(PreviewDataProperty); set => SetValue(PreviewDataProperty, value); }
        public ObservableCollection<LabelElement> Selection { get => (ObservableCollection<LabelElement>)GetValue(SelectionProperty); set => SetValue(SelectionProperty, value); }
        public double ZoomPercent { get => (double)GetValue(ZoomPercentProperty); set => SetValue(ZoomPercentProperty, value); }
        public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }
        public IBarcodeImageFactory BarcodeFactory { get => (IBarcodeImageFactory)GetValue(BarcodeFactoryProperty); set => SetValue(BarcodeFactoryProperty, value); }

        public void FitToWindow()
        {
            if (Template == null || ActualWidth <= 10 || ActualHeight <= 10) return;
            double padding = 64;
            double availableWidth = Math.Max(20, ActualWidth - padding);
            double availableHeight = Math.Max(20, ActualHeight - padding);
            double fitPpm = Math.Min(availableWidth / Template.WidthMm, availableHeight / Template.HeightMm);
            CanvasSettings settings = Template.Canvas;
            double basePpm = Math.Max(0.1, settings.BasePxPerMm);
            double percent = fitPpm / basePpm * 100;
            percent = Math.Max(settings.MinPxPerMm / basePpm * 100, Math.Min(settings.MaxPxPerMm / basePpm * 100, percent));
            ZoomPercent = Math.Max(5, Math.Min(1000, percent));
            _autoCenter = true;
            InvalidateVisual();
        }

        public void ZoomTo(double percent)
        {
            ZoomPercent = percent;
            _autoCenter = true;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            CanvasSettings settings = Template == null ? null : Template.Canvas;
            Color background = settings == null ? FallbackBackground : WpfColorHelper.Parse(settings.BackgroundColor, FallbackBackground);
            dc.DrawRectangle(new SolidColorBrush(background), null, new Rect(0, 0, ActualWidth, ActualHeight));

            if (Template == null)
            {
                DrawHint(dc, "选择或新建标签模板后开始设计");
                return;
            }

            double ppm = GetPixelsPerMm();
            if (_autoCenter) RecalculateOffset(ppm);
            var paperRect = new Rect(_offsetX, _offsetY, Template.WidthMm * ppm, Template.HeightMm * ppm);
            dc.DrawRectangle(new SolidColorBrush(WpfColorHelper.Parse(settings.PaperColor, FallbackPaper)), null, paperRect);

            DrawGrid(dc, settings, paperRect, ppm);
            DrawGuides(dc, settings, paperRect);

            dc.PushClip(new RectangleGeometry(paperRect));
            foreach (LabelElement element in Template.Elements)
                DrawElement(dc, element, ppm);
            dc.Pop();

            DrawElementBounds(dc, settings, ppm);
            DrawSelection(dc, settings, ppm);

            var borderPen = new Pen(new SolidColorBrush(Color.FromRgb(100, 116, 139)), 1);
            borderPen.Freeze();
            dc.DrawRectangle(null, borderPen, paperRect);
        }

        private void DrawGrid(DrawingContext dc, CanvasSettings settings, Rect paper, double ppm)
        {
            if (!settings.ShowGrid || ppm < settings.GridHideBelowPxPerMm || settings.GridMm <= 0) return;
            if (Template.WidthMm / settings.GridMm > 800 || Template.HeightMm / settings.GridMm > 800) return;

            var pen = new Pen(WpfColorHelper.Brush(settings.GridColor, FallbackGrid), 1);
            pen.Freeze();
            for (double x = 0; x <= Template.WidthMm + 0.001; x += settings.GridMm)
            {
                double px = paper.Left + x * ppm;
                dc.DrawLine(pen, new Point(px, paper.Top), new Point(px, paper.Bottom));
            }
            for (double y = 0; y <= Template.HeightMm + 0.001; y += settings.GridMm)
            {
                double py = paper.Top + y * ppm;
                dc.DrawLine(pen, new Point(paper.Left, py), new Point(paper.Right, py));
            }
        }

        private static void DrawGuides(DrawingContext dc, CanvasSettings settings, Rect paper)
        {
            if (!settings.ShowCenterGuides) return;
            var pen = new Pen(WpfColorHelper.Brush(settings.GuideColor, Color.FromArgb(140, 255, 80, 80)), 1)
            {
                DashStyle = new DashStyle(new double[] { 4, 4 }, 0)
            };
            pen.Freeze();
            double centerX = paper.Left + paper.Width / 2;
            double centerY = paper.Top + paper.Height / 2;
            dc.DrawLine(pen, new Point(centerX, paper.Top), new Point(centerX, paper.Bottom));
            dc.DrawLine(pen, new Point(paper.Left, centerY), new Point(paper.Right, centerY));
        }

        private void DrawElement(DrawingContext dc, LabelElement element, double ppm)
        {
            Rect rect = ToScreenRect(element, ppm);
            bool rotated = element.Rotation != 0;
            if (rotated)
            {
                var center = new Point(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);
                dc.PushTransform(new RotateTransform(element.Rotation, center.X, center.Y));
            }

            if (element is TextElement text) DrawTextElement(dc, text, rect, ppm);
            else if (element is QrCodeElement qr) DrawQrElement(dc, qr, rect);
            else if (element is BarcodeElement barcode) DrawBarcodeElement(dc, barcode, rect);
            else if (element is ImageElement image) DrawImageElement(dc, image, rect);

            if (rotated) dc.Pop();
        }

        private void DrawTextElement(DrawingContext dc, TextElement element, Rect rect, double ppm)
        {
            string text = Resolve(element.Text);
            if (string.IsNullOrWhiteSpace(text))
            {
                DrawPlaceholder(dc, rect, "文本");
                return;
            }

            var typeface = new Typeface(
                new FontFamily(string.IsNullOrWhiteSpace(element.FontName) ? "微软雅黑" : element.FontName),
                element.Italic ? FontStyles.Italic : FontStyles.Normal,
                element.Bold ? FontWeights.Bold : FontWeights.Normal,
                FontStretches.Normal);
            Brush brush = WpfColorHelper.Brush(element.ForeColor, Colors.Black);
            double fontSize = Math.Max(3, element.FontSizePt * 0.3528 * ppm);
            FormattedText formatted = CreateText(text, typeface, fontSize, brush, element.AutoWrap, rect.Width);

            if (element.AutoShrink)
            {
                const double minSize = 3;
                while (fontSize > minSize)
                {
                    bool fits = element.AutoWrap
                        ? formatted.Height <= rect.Height + 0.5
                        : formatted.Width <= rect.Width + 0.5;
                    if (fits) break;
                    fontSize -= fontSize > 20 ? 1.0 : 0.2;
                    formatted = CreateText(text, typeface, Math.Max(minSize, fontSize), brush, element.AutoWrap, rect.Width);
                }
            }

            double x = rect.Left;
            if (element.AutoWrap)
            {
                formatted.TextAlignment = ToTextAlignment(element.HAlign);
            }
            else if (element.HAlign == TextHorizontalAlignment.Center)
            {
                x = rect.Left + (rect.Width - formatted.Width) / 2;
            }
            else if (element.HAlign == TextHorizontalAlignment.Far)
            {
                x = rect.Right - formatted.Width;
            }

            double y = rect.Top;
            if (element.VAlign == TextVerticalAlignment.Center) y = rect.Top + (rect.Height - formatted.Height) / 2;
            else if (element.VAlign == TextVerticalAlignment.Far) y = rect.Bottom - formatted.Height;
            dc.DrawText(formatted, new Point(x, y));
        }

        private static FormattedText CreateText(string text, Typeface typeface, double fontSize, Brush brush, bool wrap, double width)
        {
            return new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, fontSize, brush, 1.0)
            {
                MaxTextWidth = wrap ? Math.Max(1, width) : double.PositiveInfinity,
                Trimming = TextTrimming.WordEllipsis
            };
        }

        private void DrawQrElement(DrawingContext dc, QrCodeElement element, Rect rect)
        {
            string data = Resolve(element.Data);
            if (string.IsNullOrWhiteSpace(data))
            {
                DrawPlaceholder(dc, rect, "二维码");
                return;
            }

            int width = Math.Max(16, (int)Math.Round(rect.Width));
            int height = Math.Max(16, (int)Math.Round(rect.Height));
            string key = "QR|" + data + "|" + width + "x" + height + "|" + element.Margin;
            BitmapImage image = GetBarcodeImage(key,
                () => BarcodeFactory == null ? null : BarcodeFactory.CreateQrCodePng(data, width, height, element.Margin));
            DrawCode(dc, rect, image, "二维码");
        }

        private void DrawBarcodeElement(DrawingContext dc, BarcodeElement element, Rect rect)
        {
            string data = Resolve(element.Data);
            if (string.IsNullOrWhiteSpace(data))
            {
                DrawPlaceholder(dc, rect, "条码");
                return;
            }

            int width = Math.Max(32, (int)Math.Round(rect.Width));
            int height = Math.Max(16, (int)Math.Round(rect.Height));
            string key = "BC|" + data + "|" + width + "x" + height + "|" + element.FormatName + "|" + element.ShowText;
            BitmapImage image = GetBarcodeImage(key,
                () => BarcodeFactory == null ? null : BarcodeFactory.CreateBarcodePng(data, element.FormatName, width, height, element.ShowText, 2));
            DrawCode(dc, rect, image, "条码");
        }

        private static void DrawCode(DrawingContext dc, Rect rect, BitmapImage image, string placeholder)
        {
            if (image == null)
            {
                DrawPlaceholder(dc, rect, placeholder);
                return;
            }
            dc.DrawRectangle(Brushes.White, null, rect);
            dc.DrawImage(image, rect);
        }

        private void DrawImageElement(DrawingContext dc, ImageElement element, Rect rect)
        {
            string path = Resolve(element.FilePath);
            BitmapImage image = LoadBitmap(path);
            if (image == null)
            {
                DrawPlaceholder(dc, rect, "图片");
                return;
            }

            dc.DrawRectangle(Brushes.White, null, rect);
            if (element.Stretch)
            {
                dc.DrawImage(image, rect);
                return;
            }

            double scale = Math.Min(rect.Width / image.PixelWidth, rect.Height / image.PixelHeight);
            double width = image.PixelWidth * scale;
            double height = image.PixelHeight * scale;
            dc.DrawImage(image, new Rect(rect.Left + (rect.Width - width) / 2,
                rect.Top + (rect.Height - height) / 2, width, height));
        }

        private void DrawElementBounds(DrawingContext dc, CanvasSettings settings, double ppm)
        {
            if (!settings.ShowAllElementBounds || Template == null) return;
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(110, 148, 163, 184)), 0.8)
            {
                DashStyle = new DashStyle(new double[] { 3, 3 }, 0)
            };
            pen.Freeze();
            foreach (LabelElement element in Template.Elements)
            {
                if (Selection != null && Selection.Contains(element)) continue;
                dc.DrawRectangle(null, pen, ToScreenRect(element, ppm));
            }
        }

        private void DrawSelection(DrawingContext dc, CanvasSettings settings, double ppm)
        {
            if (Selection == null || Selection.Count == 0) return;
            Color color = WpfColorHelper.Parse(settings.SelectionColor, FallbackSelection);
            var fill = new SolidColorBrush(Color.FromArgb(38, color.R, color.G, color.B));
            var border = new Pen(new SolidColorBrush(color), 1.6)
            {
                DashStyle = new DashStyle(new double[] { 4, 3 }, 0)
            };
            var handle = new SolidColorBrush(color);
            fill.Freeze();
            border.Freeze();
            handle.Freeze();

            foreach (LabelElement element in Selection)
            {
                Rect rect = ToScreenRect(element, ppm);
                dc.DrawRectangle(fill, border, rect);
                if (Selection.Count == 1)
                    dc.DrawRectangle(handle, null, new Rect(rect.Right - 4, rect.Bottom - 4, 8, 8));
            }
        }

        private static void DrawPlaceholder(DrawingContext dc, Rect rect, string label)
        {
            if (rect.Width < 4 || rect.Height < 4) return;
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(180, 148, 163, 184)), 1)
            {
                DashStyle = new DashStyle(new double[] { 3, 3 }, 0)
            };
            pen.Freeze();
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(20, 148, 163, 184)), pen, rect);
            var text = new FormattedText("[" + label + "]", CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                new Typeface("微软雅黑"), 7.5, new SolidColorBrush(Color.FromArgb(210, 100, 116, 139)), 1.0);
            dc.DrawText(text, new Point(rect.Left + (rect.Width - text.Width) / 2,
                rect.Top + (rect.Height - text.Height) / 2));
        }

        private void DrawHint(DrawingContext dc, string text)
        {
            var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                new Typeface("微软雅黑"), 14, new SolidColorBrush(Color.FromArgb(200, 203, 213, 225)), 1.0);
            dc.DrawText(formatted, new Point((ActualWidth - formatted.Width) / 2, (ActualHeight - formatted.Height) / 2));
        }

        private string Resolve(string value)
        {
            return PreviewData == null ? value ?? string.Empty : PlaceholderResolver.Resolve(value, PreviewData);
        }

        private BitmapImage GetBarcodeImage(string key, Func<byte[]> factory)
        {
            BitmapImage cached;
            if (_barcodeCache.TryGetValue(key, out cached)) return cached;
            if (factory == null) return null;
            byte[] png = factory();
            if (png == null) return null;
            BitmapImage image = BitmapImageHelper.FromPng(png) as BitmapImage;
            if (image == null) return null;
            if (_barcodeCache.Count > 128) _barcodeCache.Clear();
            _barcodeCache[key] = image;
            return image;
        }

        private BitmapImage LoadBitmap(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
            BitmapImage cached;
            if (_imageCache.TryGetValue(path, out cached)) return cached;
            try
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = new Uri(path, UriKind.Absolute);
                image.EndInit();
                image.Freeze();
                _imageCache[path] = image;
                return image;
            }
            catch
            {
                return null;
            }
        }

        private Rect ToScreenRect(LabelElement element, double ppm)
        {
            return new Rect(_offsetX + element.X * ppm, _offsetY + element.Y * ppm, element.W * ppm, element.H * ppm);
        }

        private double GetPixelsPerMm()
        {
            CanvasSettings settings = Template == null ? new CanvasSettings() : Template.Canvas;
            double basePpm = settings.BasePxPerMm <= 0 ? 8 : settings.BasePxPerMm;
            double ppm = basePpm * ZoomPercent / 100;
            return Math.Max(settings.MinPxPerMm, Math.Min(settings.MaxPxPerMm, ppm));
        }

        private void RecalculateOffset(double ppm)
        {
            if (Template == null)
            {
                _offsetX = 0;
                _offsetY = 0;
                return;
            }
            _offsetX = (ActualWidth - Template.WidthMm * ppm) / 2;
            _offsetY = (ActualHeight - Template.HeightMm * ppm) / 2;
        }

        private void OnTemplateChanged(LabelTemplate oldTemplate, LabelTemplate newTemplate)
        {
            DetachTemplate(oldTemplate);
            AttachTemplate(newTemplate);
            _autoCenter = true;
            InvalidateVisual();
            if (newTemplate != null && newTemplate.Canvas.AutoFitOnOpen)
                Dispatcher.BeginInvoke(new Action(FitToWindow), DispatcherPriority.Loaded);
        }

        private void AttachTemplate(LabelTemplate template)
        {
            _subscribedTemplate = template;
            if (template == null) return;
            template.PropertyChanged += TemplateOnPropertyChanged;
            template.Elements.CollectionChanged += ElementsOnCollectionChanged;
            template.Canvas.PropertyChanged += NestedSettingsOnPropertyChanged;
            foreach (LabelElement element in template.Elements)
                element.PropertyChanged += ElementOnPropertyChanged;
        }

        private void DetachTemplate(LabelTemplate template)
        {
            if (template == null) return;
            template.PropertyChanged -= TemplateOnPropertyChanged;
            template.Elements.CollectionChanged -= ElementsOnCollectionChanged;
            template.Canvas.PropertyChanged -= NestedSettingsOnPropertyChanged;
            foreach (LabelElement element in template.Elements)
                element.PropertyChanged -= ElementOnPropertyChanged;
            if (ReferenceEquals(_subscribedTemplate, template)) _subscribedTemplate = null;
        }

        private void TemplateOnPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LabelTemplate.Canvas)) _autoCenter = true;
            InvalidateVisual();
        }

        private void NestedSettingsOnPropertyChanged(object sender, PropertyChangedEventArgs e) => InvalidateVisual();
        private void ElementOnPropertyChanged(object sender, PropertyChangedEventArgs e) => InvalidateVisual();

        private void ElementsOnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null)
                foreach (LabelElement element in e.OldItems) element.PropertyChanged -= ElementOnPropertyChanged;
            if (e.NewItems != null)
                foreach (LabelElement element in e.NewItems) element.PropertyChanged += ElementOnPropertyChanged;
            InvalidateVisual();
        }

        private void OnSelectionChanged(ObservableCollection<LabelElement> oldSelection, ObservableCollection<LabelElement> newSelection)
        {
            if (_subscribedSelection != null) _subscribedSelection.CollectionChanged -= SelectionOnCollectionChanged;
            _subscribedSelection = newSelection;
            if (newSelection != null) newSelection.CollectionChanged += SelectionOnCollectionChanged;
            InvalidateVisual();
        }

        private void SelectionOnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

        private static void OnTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((DesignSurface)d).OnTemplateChanged(e.OldValue as LabelTemplate, e.NewValue as LabelTemplate);
        }

        private static void OnSelectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var surface = (DesignSurface)d;
            surface.OnSelectionChanged(e.OldValue as ObservableCollection<LabelElement>,
                e.NewValue as ObservableCollection<LabelElement>);
        }

        private static void OnZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var surface = (DesignSurface)d;
            surface._autoCenter = true;
            surface.InvalidateVisual();
        }

        private static void OnBarcodeFactoryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((DesignSurface)d)._barcodeCache.Clear();
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            if (_autoCenter) RecalculateOffset(GetPixelsPerMm());
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (Template == null || Selection == null) return;
            Focus();

            Point position = e.GetPosition(this);
            if (!IsReadOnly && Selection.Count == 1)
            {
                Rect handleRect = ToScreenRect(Selection[0], GetPixelsPerMm());
                if (Math.Abs(position.X - handleRect.Right) <= 9 && Math.Abs(position.Y - handleRect.Bottom) <= 9)
                {
                    _resizing = Selection[0];
                    _dragStartMm = ToMm(position);
                    _mode = DragMode.Resize;
                    CaptureMouse();
                    e.Handled = true;
                    return;
                }
            }

            Point mm = ToMm(position);
            LabelElement hit = null;
            for (int i = Template.Elements.Count - 1; i >= 0; i--)
            {
                if (!Template.Elements[i].HitTestMm(mm.X, mm.Y)) continue;
                hit = Template.Elements[i];
                break;
            }

            bool control = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
            if (hit == null)
            {
                if (!control) Selection.Clear();
                e.Handled = true;
                return;
            }

            if (control && Selection.Contains(hit))
            {
                Selection.Remove(hit);
                e.Handled = true;
                return;
            }

            if (!Selection.Contains(hit))
            {
                if (!control) Selection.Clear();
                Selection.Add(hit);
            }

            if (!IsReadOnly)
            {
                _mode = DragMode.Drag;
                _dragStartMm = mm;
                _dragOrigins.Clear();
                foreach (LabelElement element in Selection)
                    _dragOrigins[element] = new RectMm(element.X, element.Y, element.W, element.H);
                CaptureMouse();
            }
            e.Handled = true;
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.ChangedButton == MouseButton.Middle || e.ChangedButton == MouseButton.Right)
            {
                _mode = DragMode.Pan;
                _panStart = e.GetPosition(this);
                CaptureMouse();
                Cursor = Cursors.SizeAll;
                e.Handled = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Template == null) return;

            Point position = e.GetPosition(this);
            if (_mode == DragMode.Pan)
            {
                _offsetX += position.X - _panStart.X;
                _offsetY += position.Y - _panStart.Y;
                _panStart = position;
                _autoCenter = false;
                InvalidateVisual();
                return;
            }

            if (e.LeftButton != MouseButtonState.Pressed) return;
            Point mm = ToMm(position);

            if (_mode == DragMode.Resize && _resizing != null)
            {
                _resizing.W = Snap(Math.Max(2, mm.X - _resizing.X));
                _resizing.H = Snap(Math.Max(2, mm.Y - _resizing.Y));
                InvalidateVisual();
                return;
            }

            if (_mode == DragMode.Drag && _dragOrigins.Count > 0)
            {
                double deltaX = mm.X - _dragStartMm.X;
                double deltaY = mm.Y - _dragStartMm.Y;
                foreach (var entry in _dragOrigins)
                {
                    entry.Key.X = Snap(entry.Value.X + deltaX);
                    entry.Key.Y = Snap(entry.Value.Y + deltaY);
                }
                InvalidateVisual();
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            EndDrag();
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);
            EndDrag();
        }

        private void EndDrag()
        {
            if (_mode == DragMode.None) return;
            _mode = DragMode.None;
            _resizing = null;
            _dragOrigins.Clear();
            Cursor = Cursors.Arrow;
            if (IsMouseCaptured) ReleaseMouseCapture();
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (Template == null || !Template.Canvas.WheelZoom) return;
            if (Template.Canvas.WheelZoomRequireCtrl &&
                (Keyboard.Modifiers & ModifierKeys.Control) != ModifierKeys.Control) return;

            CanvasSettings settings = Template.Canvas;
            Point position = e.GetPosition(this);
            double oldPpm = GetPixelsPerMm();
            Point mm = ToMm(position);
            double factor = e.Delta > 0 ? 1.15 : 1 / 1.15;
            double targetPpm = Math.Max(settings.MinPxPerMm, Math.Min(settings.MaxPxPerMm, oldPpm * factor));
            double basePpm = settings.BasePxPerMm <= 0 ? 8 : settings.BasePxPerMm;
            double percent = targetPpm / basePpm * 100;
            if (Math.Abs(percent - ZoomPercent) < 0.01) return;

            SetCurrentValue(ZoomPercentProperty, percent);
            double newPpm = GetPixelsPerMm();
            _offsetX = position.X - mm.X * newPpm;
            _offsetY = position.Y - mm.Y * newPpm;
            _autoCenter = false;
            InvalidateVisual();
            e.Handled = true;
        }

        private Point ToMm(Point point)
        {
            double ppm = GetPixelsPerMm();
            return new Point((point.X - _offsetX) / ppm, (point.Y - _offsetY) / ppm);
        }

        private double Snap(double value)
        {
            CanvasSettings settings = Template == null ? null : Template.Canvas;
            if (settings == null || !settings.SnapToGrid || settings.GridMm <= 0) return Math.Round(value, 2);
            return Math.Round(value / settings.GridMm) * settings.GridMm;
        }

        private static TextAlignment ToTextAlignment(TextHorizontalAlignment alignment)
        {
            switch (alignment)
            {
                case TextHorizontalAlignment.Center: return TextAlignment.Center;
                case TextHorizontalAlignment.Far: return TextAlignment.Right;
                default: return TextAlignment.Left;
            }
        }

        private struct RectMm
        {
            public RectMm(double x, double y, double width, double height)
            {
                X = x;
                Y = y;
                Width = width;
                Height = height;
            }

            public readonly double X;
            public readonly double Y;
            public readonly double Width;
            public readonly double Height;
        }

        private enum DragMode
        {
            None,
            Drag,
            Resize,
            Pan
        }
    }
}
