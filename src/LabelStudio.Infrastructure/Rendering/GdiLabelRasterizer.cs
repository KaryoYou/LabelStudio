using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using LabelStudio.Application.Abstractions;
using LabelStudio.Domain.Models;
using LabelStudio.Domain.Services;
using LabelStudio.Infrastructure.Serialization;

namespace LabelStudio.Infrastructure.Rendering
{
    public sealed class GdiLabelRasterizer : ILabelRasterizer
    {
        private readonly IBarcodeImageFactory _barcodeFactory;

        public GdiLabelRasterizer(IBarcodeImageFactory barcodeFactory)
        {
            _barcodeFactory = barcodeFactory;
        }

        public byte[] RenderPng(LabelTemplate template, IReadOnlyDictionary<string, string> data, double pixelsPerMm)
        {
            using (Bitmap bitmap = RenderBitmap(template, data, pixelsPerMm))
            using (var stream = new MemoryStream())
            {
                bitmap.Save(stream, ImageFormat.Png);
                return stream.ToArray();
            }
        }

        public Bitmap RenderBitmap(LabelTemplate template, IReadOnlyDictionary<string, string> data, int dpi)
        {
            return RenderBitmap(template, data, dpi / 25.4);
        }

        public Bitmap RenderBitmap(LabelTemplate template, IReadOnlyDictionary<string, string> data, double pixelsPerMm)
        {
            if (template == null) throw new ArgumentNullException(nameof(template));
            if (pixelsPerMm <= 0) pixelsPerMm = 8;

            int width = Math.Max(1, (int)Math.Round(template.WidthMm * pixelsPerMm));
            int height = Math.Max(1, (int)Math.Round(template.HeightMm * pixelsPerMm));

            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            bitmap.SetResolution((float)(pixelsPerMm * 25.4), (float)(pixelsPerMm * 25.4));

            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.White);
                graphics.PageUnit = GraphicsUnit.Pixel;
                Func<string, string> resolver = data == null
                    ? (Func<string, string>)(value => value ?? string.Empty)
                    : value => PlaceholderResolver.Resolve(value, data);

                Render(graphics, template, pixelsPerMm, resolver);
            }

            return bitmap;
        }

        private void Render(Graphics graphics, LabelTemplate template, double pixelsPerMm, Func<string, string> resolver)
        {
            foreach (LabelElement element in template.Elements)
            {
                GraphicsState state = graphics.Save();
                try
                {
                    ConfigureGraphics(graphics, element);

                    if (element.Rotation != 0)
                    {
                        float centerX = (float)((element.X + element.W / 2) * pixelsPerMm);
                        float centerY = (float)((element.Y + element.H / 2) * pixelsPerMm);
                        graphics.TranslateTransform(centerX, centerY);
                        graphics.RotateTransform(element.Rotation);
                        graphics.TranslateTransform(-centerX, -centerY);
                    }

                    var textElement = element as TextElement;
                    if (textElement != null)
                    {
                        DrawText(graphics, textElement, pixelsPerMm, resolver);
                        continue;
                    }

                    var qrElement = element as QrCodeElement;
                    if (qrElement != null)
                    {
                        DrawQrCode(graphics, qrElement, pixelsPerMm, resolver);
                        continue;
                    }

                    var barcodeElement = element as BarcodeElement;
                    if (barcodeElement != null)
                    {
                        DrawBarcode(graphics, barcodeElement, pixelsPerMm, resolver);
                        continue;
                    }

                    var imageElement = element as ImageElement;
                    if (imageElement != null)
                    {
                        DrawImage(graphics, imageElement, pixelsPerMm, resolver);
                    }
                }
                finally
                {
                    graphics.Restore(state);
                }
            }
        }

        private static void ConfigureGraphics(Graphics graphics, LabelElement element)
        {
            if (element is QrCodeElement || element is BarcodeElement)
            {
                graphics.SmoothingMode = SmoothingMode.None;
                graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
                graphics.CompositingQuality = CompositingQuality.HighSpeed;
            }
            else if (element is ImageElement)
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.CompositingQuality = CompositingQuality.HighQuality;
            }
            else
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.CompositingQuality = CompositingQuality.Default;
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            }
        }

        private static void DrawText(Graphics graphics, TextElement element, double pixelsPerMm, Func<string, string> resolver)
        {
            RectangleF rect = ToRect(element, pixelsPerMm);
            string text = resolver(element.Text) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(text))
            {
                DrawPlaceholder(graphics, rect, "文本");
                return;
            }

            float sizePx = (float)(element.FontSizePt * 0.3528 * pixelsPerMm);
            if (sizePx < 4) sizePx = 4;

            FontStyle style = FontStyle.Regular;
            if (element.Bold) style |= FontStyle.Bold;
            if (element.Italic) style |= FontStyle.Italic;

            using (var brush = new SolidBrush(LabelColorParser.Parse(element.ForeColor, Color.Black)))
            using (var format = new StringFormat
            {
                Alignment = ToStringAlignment(element.HAlign),
                LineAlignment = ToStringAlignment(element.VAlign),
                Trimming = StringTrimming.Word,
                FormatFlags = element.AutoWrap ? 0 : StringFormatFlags.NoWrap
            })
            {
                if (element.AutoShrink)
                {
                    const float minSizePx = 4f;
                    float currentSizePx = sizePx;
                    while (currentSizePx > minSizePx)
                    {
                        using (var measureFont = new Font(element.FontName, currentSizePx, style, GraphicsUnit.Pixel))
                        {
                            SizeF measured = element.AutoWrap
                                ? graphics.MeasureString(text, measureFont, new SizeF(rect.Width, float.MaxValue), format)
                                : graphics.MeasureString(text, measureFont, new SizeF(float.MaxValue, float.MaxValue), format);

                            bool fits = element.AutoWrap
                                ? measured.Height <= rect.Height
                                : measured.Width <= rect.Width;
                            if (fits) break;
                        }

                        currentSizePx -= currentSizePx > 20 ? 1.0f : 0.2f;
                    }
                    sizePx = Math.Max(minSizePx, currentSizePx);
                }

                using (var font = new Font(element.FontName, sizePx, style, GraphicsUnit.Pixel))
                {
                    var drawRect = new RectangleF(rect.X, rect.Y, rect.Width + 2, rect.Height + 2);
                    graphics.DrawString(text, font, brush, drawRect, format);
                }
            }
        }

        private void DrawQrCode(Graphics graphics, QrCodeElement element, double pixelsPerMm, Func<string, string> resolver)
        {
            RectangleF rect = ToRect(element, pixelsPerMm);
            string data = resolver(element.Data) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(data))
            {
                DrawPlaceholder(graphics, rect, "二维码");
                return;
            }

            int pixelWidth = Math.Max(16, (int)Math.Round(rect.Width));
            int pixelHeight = Math.Max(16, (int)Math.Round(rect.Height));
            byte[] png = _barcodeFactory.CreateQrCodePng(data, pixelWidth, pixelHeight, element.Margin);
            if (png == null)
            {
                DrawPlaceholder(graphics, rect, "二维码(无效)");
                return;
            }

            using (var stream = new MemoryStream(png))
            using (Image image = Image.FromStream(stream))
            using (var white = new SolidBrush(Color.White))
            {
                graphics.FillRectangle(white, rect);
                graphics.DrawImage(image, rect);
            }
        }

        private void DrawBarcode(Graphics graphics, BarcodeElement element, double pixelsPerMm, Func<string, string> resolver)
        {
            RectangleF rect = ToRect(element, pixelsPerMm);
            string data = resolver(element.Data) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(data))
            {
                DrawPlaceholder(graphics, rect, "条码");
                return;
            }

            int pixelWidth = Math.Max(32, (int)Math.Round(rect.Width));
            int pixelHeight = Math.Max(16, (int)Math.Round(rect.Height));
            byte[] png = _barcodeFactory.CreateBarcodePng(data, element.FormatName, pixelWidth, pixelHeight, element.ShowText, 2);
            if (png == null)
            {
                DrawPlaceholder(graphics, rect, "条码(无效)");
                return;
            }

            using (var stream = new MemoryStream(png))
            using (Image image = Image.FromStream(stream))
            using (var white = new SolidBrush(Color.White))
            {
                graphics.FillRectangle(white, rect);
                graphics.DrawImage(image, rect);
            }
        }

        private static void DrawImage(Graphics graphics, ImageElement element, double pixelsPerMm, Func<string, string> resolver)
        {
            RectangleF rect = ToRect(element, pixelsPerMm);
            string path = resolver(element.FilePath) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                DrawPlaceholder(graphics, rect, "图片");
                return;
            }

            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image image = Image.FromStream(stream))
                using (var white = new SolidBrush(Color.White))
                {
                    graphics.FillRectangle(white, rect);
                    if (element.Stretch)
                    {
                        graphics.DrawImage(image, rect);
                        return;
                    }

                    float scale = Math.Min(rect.Width / image.Width, rect.Height / image.Height);
                    float width = image.Width * scale;
                    float height = image.Height * scale;
                    float x = rect.X + (rect.Width - width) / 2f;
                    float y = rect.Y + (rect.Height - height) / 2f;
                    graphics.DrawImage(image, x, y, width, height);
                }
            }
            catch
            {
                DrawPlaceholder(graphics, rect, "图片(读取失败)");
            }
        }

        private static RectangleF ToRect(LabelElement element, double pixelsPerMm)
        {
            return new RectangleF(
                (float)(element.X * pixelsPerMm),
                (float)(element.Y * pixelsPerMm),
                (float)(element.W * pixelsPerMm),
                (float)(element.H * pixelsPerMm));
        }

        private static StringAlignment ToStringAlignment(TextHorizontalAlignment alignment)
        {
            switch (alignment)
            {
                case TextHorizontalAlignment.Near: return StringAlignment.Near;
                case TextHorizontalAlignment.Far: return StringAlignment.Far;
                default: return StringAlignment.Center;
            }
        }

        private static StringAlignment ToStringAlignment(TextVerticalAlignment alignment)
        {
            switch (alignment)
            {
                case TextVerticalAlignment.Near: return StringAlignment.Near;
                case TextVerticalAlignment.Far: return StringAlignment.Far;
                default: return StringAlignment.Center;
            }
        }

        private static void DrawPlaceholder(Graphics graphics, RectangleF rect, string label)
        {
            if (rect.Width < 2 || rect.Height < 2) return;
            using (var pen = new Pen(Color.FromArgb(170, 130, 130, 130)) { DashStyle = DashStyle.Dash })
            using (var brush = new SolidBrush(Color.FromArgb(210, 110, 110, 110)))
            using (var font = new Font("微软雅黑", 7f))
            using (var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter
            })
            {
                graphics.DrawRectangle(pen, rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1, rect.Height - 1);
                graphics.DrawString("[" + (label ?? "空") + "]", font, brush, rect, format);
            }
        }
    }
}
