using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using LabelStudio.Application.Abstractions;
using LabelStudio.Application.Models;
using LabelStudio.Application.Services;
using LabelStudio.Domain.Models;
using LabelStudio.Presentation.Common;
using LabelStudio.Presentation.Navigation;
using LabelStudio.Presentation.Services;

namespace LabelStudio.Presentation.ViewModels
{
    public sealed class LabelDesignerViewModel : PageViewModel
    {
        private readonly LabelTemplateService _templateService;
        private readonly LabelDataService _dataService;
        private readonly LabelExportService _exportService;
        private readonly LabelPrintCoordinator _printCoordinator;
        private readonly IPrinterCatalog _printerCatalog;
        private readonly IDialogService _dialogs;
        private readonly LabelWorkspace _workspace;
        private readonly INavigationService _navigation;
        private readonly IBarcodeImageFactory _barcodeFactory;

        private LabelTemplate _template;
        private LabelElement _selectedElement;
        private object _inspectorTarget;
        private IReadOnlyDictionary<string, string> _previewData;
        private IReadOnlyList<OptionItem> _printerOptions;
        private bool _isBusy;
        private bool _isDirty;
        private bool _hasPreviewData;
        private double _zoomPercent = 100;
        private string _statusText = "就绪";

        public LabelDesignerViewModel(
            LabelTemplateService templateService,
            LabelDataService dataService,
            LabelExportService exportService,
            LabelPrintCoordinator printCoordinator,
            IPrinterCatalog printerCatalog,
            IDialogService dialogs,
            IBarcodeImageFactory barcodeFactory,
            LabelWorkspace workspace,
            INavigationService navigation)
        {
            _templateService = templateService;
            _dataService = dataService;
            _exportService = exportService;
            _printCoordinator = printCoordinator;
            _printerCatalog = printerCatalog;
            _dialogs = dialogs;
            _barcodeFactory = barcodeFactory;
            _workspace = workspace;
            _navigation = navigation;

            SelectedElements = new ObservableCollection<LabelElement>();
            PreviewFields = new ObservableCollection<FieldValueItem>();
            PaperSizeNames = new ObservableCollection<string>();
            SelectedElements.CollectionChanged += (s, e) => UpdateSelectionState();
            _workspace.PropertyChanged += OnWorkspacePropertyChanged;

            NewCommand = new RelayCommand(NewTemplate);
            OpenCommand = new RelayCommand(OpenTemplate);
            SaveCommand = new RelayCommand(() => SaveTemplate(false));
            SaveAsCommand = new RelayCommand(() => SaveTemplate(true));
            AddTextCommand = new RelayCommand(() => AddElement(new TextElement { W = 30, H = 8, FontSizePt = 10 }));
            AddQrCodeCommand = new RelayCommand(() => AddElement(new QrCodeElement { W = 20, H = 20 }));
            AddBarcodeCommand = new RelayCommand(() => AddElement(new BarcodeElement { W = 32, H = 12 }));
            AddImageCommand = new RelayCommand(AddImageElement);
            CopyCommand = new RelayCommand(CopySelection, CanEditSelection);
            DeleteCommand = new RelayCommand(DeleteSelection, CanEditSelection);
            BringToFrontCommand = new RelayCommand(BringToFront, CanEditSelection);
            SendToBackCommand = new RelayCommand(SendToBack, CanEditSelection);
            AlignLeftCommand = new RelayCommand(AlignLeft, CanEditMultiple);
            AlignCenterCommand = new RelayCommand(AlignCenterHorizontal, CanEditMultiple);
            AlignRightCommand = new RelayCommand(AlignRight, CanEditMultiple);
            AlignTopCommand = new RelayCommand(AlignTop, CanEditMultiple);
            AlignMiddleCommand = new RelayCommand(AlignCenterVertical, CanEditMultiple);
            AlignBottomCommand = new RelayCommand(AlignBottom, CanEditMultiple);
            CanvasCenterHCommand = new RelayCommand(CenterToCanvasHorizontal, CanEditSelection);
            CanvasCenterVCommand = new RelayCommand(CenterToCanvasVertical, CanEditSelection);
            CanvasCenterBothCommand = new RelayCommand(CenterToCanvasBoth, CanEditSelection);
            SameWidthCommand = new RelayCommand(MakeSameWidth, CanEditMultiple);
            SameHeightCommand = new RelayCommand(MakeSameHeight, CanEditMultiple);
            SameSizeCommand = new RelayCommand(MakeSameSize, CanEditMultiple);
            CollapseHorizontalCommand = new RelayCommand(CollapseHorizontal, CanEditMultiple);
            CollapseVerticalCommand = new RelayCommand(CollapseVertical, CanEditMultiple);
            DistributeHorizontalCommand = new RelayCommand(DistributeHorizontally, () => SelectionCount >= 3);
            ZoomInCommand = new RelayCommand(() => ZoomPercent = Math.Min(800, ZoomPercent * 1.25));
            ZoomOutCommand = new RelayCommand(() => ZoomPercent = Math.Max(10, ZoomPercent / 1.25));
            FitCommand = new RelayCommand(() => CanvasHost?.FitToWindow());
            ActualSizeCommand = new RelayCommand(() => ZoomPercent = 100);
            ResetCanvasCommand = new RelayCommand(ResetCanvasSettings);
            LoadDataCommand = new AsyncRelayCommand(LoadDataAsync, () => !IsBusy);
            ExportImagesCommand = new AsyncRelayCommand(ExportImagesAsync, () => !IsBusy);
            LayoutSummaryCommand = new RelayCommand(ShowLayoutSummary);
            PreviewCommand = new RelayCommand(() => Print(true));
            PrintCommand = new RelayCommand(() => Print(false));
            RefreshPaperSizesCommand = new RelayCommand(RefreshPaperSizes);
            BrowseImageCommand = new RelayCommand<LabelElement>(BrowseImage);
            GoToPrintCommand = new RelayCommand(() => _navigation.Navigate(MenuCatalog.Printer));

            LabelTemplate initial = _workspace.Template ?? _templateService.CreateSample();
            SetTemplate(initial, _workspace.TemplatePath, false);
            ApplyDataPreview();
            RefreshPrinterCatalog();
        }

        public override string Title => "标签设计";
        public override string Subtitle => "设计一次，之后用 Excel 数据批量复用";

        public ObservableCollection<LabelElement> SelectedElements { get; }
        public ObservableCollection<FieldValueItem> PreviewFields { get; }
        public ObservableCollection<string> PaperSizeNames { get; }
        public IBarcodeImageFactory BarcodeFactory => _barcodeFactory;
        public IDesignCanvas CanvasHost { get; set; }

        public LabelTemplate Template
        {
            get => _template;
            private set
            {
                if (!SetProperty(ref _template, value)) return;
                RaisePropertyChanged(nameof(ElementCountText));
                RaisePropertyChanged(nameof(TemplateSummary));
            }
        }

        public string TemplateSummary => _template == null
            ? "未选择模板"
            : string.Format("{0} · {1:0.##}×{2:0.##} mm", _template.Name, _template.WidthMm, _template.HeightMm);

        public string ElementCountText => _template == null ? "0 个元素" : _template.Elements.Count + " 个元素";
        public IReadOnlyList<OptionItem> PrinterOptions { get => _printerOptions; private set => SetProperty(ref _printerOptions, value); }
        public string SelectedPrinter
        {
            get => _template == null ? string.Empty : _template.PrintSettings.PrinterName;
            set
            {
                if (_template == null || value == null) return;
                if (string.Equals(_template.PrintSettings.PrinterName, value, StringComparison.Ordinal)) return;
                _template.PrintSettings.PrinterName = value;
                RaisePropertyChanged();
            }
        }

        public string SelectedPaperSize
        {
            get => _template == null ? PrintSettings.TemplatePaperSize : _template.PrintSettings.PaperSizeName;
            set
            {
                if (_template == null || value == null) return;
                if (string.Equals(_template.PrintSettings.PaperSizeName, value, StringComparison.Ordinal)) return;
                _template.PrintSettings.PaperSizeName = value;
                RaisePropertyChanged();
            }
        }

        public IReadOnlyDictionary<string, string> PreviewData { get => _previewData; private set => SetProperty(ref _previewData, value); }
        public bool HasPreviewData { get => _hasPreviewData; private set => SetProperty(ref _hasPreviewData, value); }
        public LabelElement SelectedElement { get => _selectedElement; private set => SetProperty(ref _selectedElement, value); }
        public object InspectorTarget { get => _inspectorTarget; private set => SetProperty(ref _inspectorTarget, value); }
        public int SelectionCount => SelectedElements.Count;
        public bool HasSelection => SelectionCount > 0;
        public bool IsMultiSelection => SelectionCount > 1;

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (!SetProperty(ref _isBusy, value)) return;
                RaiseCommandStates();
            }
        }

        public bool IsDirty
        {
            get => _isDirty;
            private set
            {
                if (!SetProperty(ref _isDirty, value)) return;
                RaisePropertyChanged(nameof(DirtyText));
            }
        }

        public string DirtyText => IsDirty ? "● 未保存" : "已保存";

        public double ZoomPercent
        {
            get => _zoomPercent;
            set
            {
                double clamped = Math.Max(5, Math.Min(1000, value));
                if (!SetProperty(ref _zoomPercent, clamped)) return;
                RaisePropertyChanged(nameof(ZoomText));
            }
        }

        public string ZoomText => Math.Round(ZoomPercent) + "%";
        public string StatusText { get => _statusText; private set => SetProperty(ref _statusText, value); }

        public ICommand NewCommand { get; }
        public ICommand OpenCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand SaveAsCommand { get; }
        public ICommand AddTextCommand { get; }
        public ICommand AddQrCodeCommand { get; }
        public ICommand AddBarcodeCommand { get; }
        public ICommand AddImageCommand { get; }
        public ICommand CopyCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand BringToFrontCommand { get; }
        public ICommand SendToBackCommand { get; }
        public ICommand AlignLeftCommand { get; }
        public ICommand AlignCenterCommand { get; }
        public ICommand AlignRightCommand { get; }
        public ICommand AlignTopCommand { get; }
        public ICommand AlignMiddleCommand { get; }
        public ICommand AlignBottomCommand { get; }
        public ICommand CanvasCenterHCommand { get; }
        public ICommand CanvasCenterVCommand { get; }
        public ICommand CanvasCenterBothCommand { get; }
        public ICommand SameWidthCommand { get; }
        public ICommand SameHeightCommand { get; }
        public ICommand SameSizeCommand { get; }
        public ICommand CollapseHorizontalCommand { get; }
        public ICommand CollapseVerticalCommand { get; }
        public ICommand DistributeHorizontalCommand { get; }
        public ICommand ZoomInCommand { get; }
        public ICommand ZoomOutCommand { get; }
        public ICommand FitCommand { get; }
        public ICommand ActualSizeCommand { get; }
        public ICommand ResetCanvasCommand { get; }
        public ICommand LoadDataCommand { get; }
        public ICommand ExportImagesCommand { get; }
        public ICommand LayoutSummaryCommand { get; }
        public ICommand PreviewCommand { get; }
        public ICommand PrintCommand { get; }
        public ICommand RefreshPaperSizesCommand { get; }
        public ICommand BrowseImageCommand { get; }
        public ICommand GoToPrintCommand { get; }

        public override void OnActivated()
        {
            if (_workspace.Template != null && !ReferenceEquals(_workspace.Template, _template))
                SetTemplate(_workspace.Template, _workspace.TemplatePath, false);
            if (_template != null && _template.Canvas.AutoFitOnOpen)
                CanvasHost?.FitToWindow();
        }

        private void SetTemplate(LabelTemplate template, string path, bool markDirty)
        {
            DetachTemplate(_template);
            _template = template ?? _templateService.CreateBlank();
            _workspace.Template = _template;
            _workspace.TemplatePath = path;
            AttachTemplate(_template);
            SelectedElements.Clear();
            IsDirty = markDirty;
            UpdateSelectionState();
            RefreshPaperSizes();
            RaisePropertyChanged(nameof(Template));
            RaisePropertyChanged(nameof(TemplateSummary));
            RaisePropertyChanged(nameof(ElementCountText));
            RaisePropertyChanged(nameof(SelectedPrinter));
            RaisePropertyChanged(nameof(SelectedPaperSize));
            StatusText = string.IsNullOrWhiteSpace(path) ? "当前使用内置模板" : "已加载 " + Path.GetFileName(path);
        }

        private void AttachTemplate(LabelTemplate template)
        {
            if (template == null) return;
            template.PropertyChanged += OnTemplatePropertyChanged;
            template.Elements.CollectionChanged += OnElementsCollectionChanged;
            template.Canvas.PropertyChanged += OnNestedSettingsChanged;
            template.PrintSettings.PropertyChanged += OnNestedSettingsChanged;
            foreach (LabelElement element in template.Elements)
                element.PropertyChanged += OnElementPropertyChanged;
            SelectedElements.Clear();
            RaisePropertyChanged(nameof(InspectorTarget));
        }

        private void DetachTemplate(LabelTemplate template)
        {
            if (template == null) return;
            template.PropertyChanged -= OnTemplatePropertyChanged;
            template.Elements.CollectionChanged -= OnElementsCollectionChanged;
            template.Canvas.PropertyChanged -= OnNestedSettingsChanged;
            template.PrintSettings.PropertyChanged -= OnNestedSettingsChanged;
            foreach (LabelElement element in template.Elements)
                element.PropertyChanged -= OnElementPropertyChanged;
        }

        private void OnTemplatePropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LabelTemplate.Canvas) || e.PropertyName == nameof(LabelTemplate.PrintSettings))
                AttachTemplate(_template);
            if (e.PropertyName == nameof(LabelTemplate.WidthMm) || e.PropertyName == nameof(LabelTemplate.HeightMm) ||
                e.PropertyName == nameof(LabelTemplate.Name))
            {
                RaisePropertyChanged(nameof(TemplateSummary));
                MarkDirty();
            }
        }

        private void OnNestedSettingsChanged(object sender, PropertyChangedEventArgs e)
        {
            if (sender is PrintSettings settings && e.PropertyName == nameof(PrintSettings.PrinterName))
            {
                RefreshPaperSizes();
                RaisePropertyChanged(nameof(SelectedPrinter));
                RaisePropertyChanged(nameof(SelectedPaperSize));
            }
            else if (e.PropertyName == nameof(PrintSettings.PaperSizeName))
            {
                RaisePropertyChanged(nameof(SelectedPaperSize));
            }
            MarkDirty();
        }

        private void OnElementsCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null)
            {
                foreach (LabelElement element in e.OldItems)
                {
                    element.PropertyChanged -= OnElementPropertyChanged;
                    SelectedElements.Remove(element);
                }
            }
            if (e.NewItems != null)
            {
                foreach (LabelElement element in e.NewItems)
                    element.PropertyChanged += OnElementPropertyChanged;
            }
            RaisePropertyChanged(nameof(ElementCountText));
            UpdateSelectionState();
            MarkDirty();
        }

        private void OnElementPropertyChanged(object sender, PropertyChangedEventArgs e) => MarkDirty();
        private void MarkDirty() => IsDirty = true;

        private void UpdateSelectionState()
        {
            SelectedElement = SelectionCount == 1 ? SelectedElements[0] : null;
            InspectorTarget = SelectionCount == 0 ? (object)_template : SelectionCount == 1 ? SelectedElements[0] : null;
            RaisePropertyChanged(nameof(SelectionCount));
            RaisePropertyChanged(nameof(HasSelection));
            RaisePropertyChanged(nameof(IsMultiSelection));
            RaiseCommandStates();
        }

        private void RaiseCommandStates()
        {
            var commands = new[]
            {
                CopyCommand, DeleteCommand, BringToFrontCommand, SendToBackCommand,
                AlignLeftCommand, AlignCenterCommand, AlignRightCommand, AlignTopCommand,
                AlignMiddleCommand, AlignBottomCommand, CanvasCenterHCommand, CanvasCenterVCommand,
                CanvasCenterBothCommand, SameWidthCommand, SameHeightCommand, SameSizeCommand,
                CollapseHorizontalCommand, CollapseVerticalCommand, DistributeHorizontalCommand,
                LoadDataCommand, ExportImagesCommand
            };
            foreach (ICommand command in commands)
            {
                var relay = command as RelayCommand;
                if (relay != null) { relay.RaiseCanExecuteChanged(); continue; }
                var asyncRelay = command as AsyncRelayCommand;
                if (asyncRelay != null) { asyncRelay.RaiseCanExecuteChanged(); continue; }
                var generic = command as RelayCommand<LabelElement>;
                if (generic != null) generic.RaiseCanExecuteChanged();
            }
        }

        private bool CanEditSelection() => SelectionCount > 0;
        private bool CanEditMultiple() => SelectionCount > 1;
        private List<LabelElement> SelectionElements() => SelectedElements.ToList();

        private void OnWorkspacePropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LabelWorkspace.Template) && _workspace.Template != null &&
                !ReferenceEquals(_workspace.Template, _template))
            {
                SetTemplate(_workspace.Template, _workspace.TemplatePath, false);
            }
        }

        private void ApplyDataPreview()
        {
            PreviewFields.Clear();
            LabelData data = _workspace.Data;
            if (data == null || data.IsEmpty)
            {
                PreviewData = null;
                HasPreviewData = false;
                return;
            }
            IReadOnlyDictionary<string, string> first = data.FirstRow;
            foreach (string column in data.Columns)
            {
                string value;
                first.TryGetValue(column, out value);
                PreviewFields.Add(new FieldValueItem(column, value ?? string.Empty));
            }
            PreviewData = first;
            HasPreviewData = PreviewFields.Count > 0;
        }

        private static string MakeSafeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "标签模板";
            foreach (char invalid in Path.GetInvalidFileNameChars())
                name = name.Replace(invalid, '_');
            return name.Trim();
        }

        private void NewTemplate()
        {
            if (!ConfirmDiscard()) return;
            SetTemplate(_templateService.CreateBlank(), null, false);
            _workspace.Data = LabelData.Empty;
            _workspace.DataPath = null;
            PreviewFields.Clear();
            PreviewData = null;
            HasPreviewData = false;
            StatusText = "已新建空白模板";
        }

        private void OpenTemplate()
        {
            if (!ConfirmDiscard()) return;
            string path = _dialogs.OpenFile("打开标签模板", "标签模板 (*.json)|*.json|所有文件 (*.*)|*.*");
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                LabelTemplate template = _templateService.Load(path);
                SetTemplate(template, path, false);
                ApplyDataPreview();
            }
            catch (Exception ex)
            {
                _dialogs.Error("模板加载失败：" + ex.Message);
            }
        }

        private void SaveTemplate(bool saveAs)
        {
            if (_template == null) return;
            string path = _workspace.TemplatePath;
            if (saveAs || string.IsNullOrWhiteSpace(path))
            {
                string safeName = MakeSafeFileName(_template.Name);
                path = _dialogs.SaveFile("保存标签模板", "标签模板 (*.json)|*.json", safeName + ".json");
                if (string.IsNullOrWhiteSpace(path)) return;
            }

            try
            {
                _templateService.Save(_template, path);
                _workspace.TemplatePath = path;
                IsDirty = false;
                StatusText = "已保存 " + Path.GetFileName(path);
            }
            catch (Exception ex)
            {
                _dialogs.Error("模板保存失败：" + ex.Message);
            }
        }

        private bool ConfirmDiscard()
        {
            if (!IsDirty) return true;
            return _dialogs.Confirm("当前模板有未保存的修改，继续会丢失这些修改。是否继续？", "确认");
        }

        private void AddImageElement()
        {
            string path = _dialogs.OpenFile("选择图片", "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件 (*.*)|*.*");
            if (string.IsNullOrWhiteSpace(path)) return;
            AddElement(new ImageElement { W = 20, H = 20, FilePath = path });
        }

        private void AddElement(LabelElement element)
        {
            if (_template == null || element == null) return;
            element.X = Math.Round((_template.WidthMm - element.W) / 2, 1);
            element.Y = Math.Round((_template.HeightMm - element.H) / 2, 1);
            _template.Elements.Add(element);
            SelectedElements.Clear();
            SelectedElements.Add(element);
            StatusText = "已添加 " + element.Name;
        }

        private void CopySelection()
        {
            if (_template == null || SelectionCount == 0) return;
            var copies = SelectionElements().Select(_templateService.CloneElement).ToList();
            foreach (LabelElement copy in copies)
                _template.Elements.Add(copy);
            SelectedElements.Clear();
            foreach (LabelElement copy in copies)
                SelectedElements.Add(copy);
            StatusText = "已复制 " + copies.Count + " 个元素";
        }

        private void DeleteSelection()
        {
            if (_template == null || SelectionCount == 0) return;
            var selected = SelectionElements();
            foreach (LabelElement element in selected)
                _template.Elements.Remove(element);
            SelectedElements.Clear();
            StatusText = "已删除 " + selected.Count + " 个元素";
        }

        private void BringToFront()
        {
            var selected = SelectionElements();
            foreach (LabelElement element in selected)
                _template.Elements.Remove(element);
            foreach (LabelElement element in selected)
                _template.Elements.Add(element);
        }

        private void SendToBack()
        {
            var selected = SelectionElements();
            foreach (LabelElement element in selected)
                _template.Elements.Remove(element);
            for (int i = 0; i < selected.Count; i++)
                _template.Elements.Insert(i, selected[i]);
        }

        private void AlignLeft()
        {
            double value = SelectedElements.Min(element => element.X);
            foreach (LabelElement element in SelectedElements) element.X = value;
        }

        private void AlignRight()
        {
            double value = SelectedElements.Max(element => element.X + element.W);
            foreach (LabelElement element in SelectedElements) element.X = Math.Round(value - element.W, 1);
        }

        private void AlignCenterHorizontal()
        {
            double left = SelectedElements.Min(element => element.X);
            double right = SelectedElements.Max(element => element.X + element.W);
            double center = (left + right) / 2;
            foreach (LabelElement element in SelectedElements) element.X = Math.Round(center - element.W / 2, 1);
        }

        private void AlignTop()
        {
            double value = SelectedElements.Min(element => element.Y);
            foreach (LabelElement element in SelectedElements) element.Y = value;
        }

        private void AlignBottom()
        {
            double value = SelectedElements.Max(element => element.Y + element.H);
            foreach (LabelElement element in SelectedElements) element.Y = Math.Round(value - element.H, 1);
        }

        private void AlignCenterVertical()
        {
            double top = SelectedElements.Min(element => element.Y);
            double bottom = SelectedElements.Max(element => element.Y + element.H);
            double center = (top + bottom) / 2;
            foreach (LabelElement element in SelectedElements) element.Y = Math.Round(center - element.H / 2, 1);
        }

        private void CenterToCanvasHorizontal()
        {
            foreach (LabelElement element in SelectedElements)
                element.X = Math.Round((_template.WidthMm - element.W) / 2, 1);
        }

        private void CenterToCanvasVertical()
        {
            foreach (LabelElement element in SelectedElements)
                element.Y = Math.Round((_template.HeightMm - element.H) / 2, 1);
        }

        private void CenterToCanvasBoth()
        {
            CenterToCanvasHorizontal();
            CenterToCanvasVertical();
        }

        private void MakeSameWidth()
        {
            double width = SelectedElements[0].W;
            foreach (LabelElement element in SelectedElements) element.W = width;
        }

        private void MakeSameHeight()
        {
            double height = SelectedElements[0].H;
            foreach (LabelElement element in SelectedElements) element.H = height;
        }

        private void MakeSameSize()
        {
            double width = SelectedElements[0].W;
            double height = SelectedElements[0].H;
            foreach (LabelElement element in SelectedElements)
            {
                element.W = width;
                element.H = height;
            }
        }

        private void CollapseHorizontal()
        {
            var sorted = SelectedElements.OrderBy(element => element.X).ToList();
            double current = sorted[0].X;
            foreach (LabelElement element in sorted)
            {
                element.X = Math.Round(current, 1);
                current += element.W;
            }
        }

        private void CollapseVertical()
        {
            var sorted = SelectedElements.OrderBy(element => element.Y).ToList();
            double current = sorted[0].Y;
            foreach (LabelElement element in sorted)
            {
                element.Y = Math.Round(current, 1);
                current += element.H;
            }
        }

        private void DistributeHorizontally()
        {
            var sorted = SelectedElements.OrderBy(element => element.X).ToList();
            double left = sorted.First().X;
            double right = sorted.Last().X + sorted.Last().W;
            double occupied = sorted.Sum(element => element.W);
            double gap = (right - left - occupied) / (sorted.Count - 1);
            double current = left;
            foreach (LabelElement element in sorted)
            {
                element.X = Math.Round(current, 1);
                current += element.W + gap;
            }
        }

        private void ResetCanvasSettings()
        {
            if (_template == null) return;
            _template.Canvas.ResetToDefault();
            CanvasHost?.FitToWindow();
            StatusText = "画布设置已恢复默认";
        }

        private async Task LoadDataAsync()
        {
            string path = _dialogs.OpenFile("加载打印数据", "Excel 文件 (*.xlsx;*.xls;*.xlsm)|*.xlsx;*.xls;*.xlsm|所有文件 (*.*)|*.*");
            if (string.IsNullOrWhiteSpace(path)) return;

            IsBusy = true;
            StatusText = "正在读取 Excel 数据...";
            try
            {
                LabelData data = await Task.Run(() => _dataService.Load(path));
                if (data.IsEmpty)
                {
                    _dialogs.Warning("Excel 中没有读取到有效数据。");
                    StatusText = "Excel 没有有效数据";
                    return;
                }

                _workspace.Data = data;
                _workspace.DataPath = path;
                ApplyDataPreview();
                StatusText = string.Format("已加载 {0} 条数据、{1} 个字段", data.Count, data.Columns.Count);
            }
            catch (Exception ex)
            {
                _dialogs.Error("读取 Excel 失败：" + ex.Message);
                StatusText = "读取 Excel 失败";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool EnsureReadyForOutput()
        {
            if (_template == null || _template.Elements.Count == 0)
            {
                _dialogs.Warning("当前模板没有任何元素，请先添加内容。");
                return false;
            }
            if (_workspace.Data == null || _workspace.Data.IsEmpty)
            {
                _dialogs.Warning("请先加载 Excel 数据。");
                return false;
            }
            return true;
        }

        private async Task ExportImagesAsync()
        {
            if (!EnsureReadyForOutput()) return;

            string directory = _dialogs.SelectFolder("选择标签图片输出目录");
            if (string.IsNullOrWhiteSpace(directory)) return;

            IsBusy = true;
            StatusText = "正在导出标签图片...";
            try
            {
                ExportResult result = await Task.Run(() => _exportService.ExportPng(
                    _template,
                    _workspace.Data,
                    directory,
                    MakeSafeFileName(_template.Name)));
                _dialogs.Info(string.Format("已导出 {0} 张标签图片。\n\n{1}", result.Count, result.OutputDirectory), "导出完成");
                StatusText = "已导出 " + result.Count + " 张图片";
            }
            catch (Exception ex)
            {
                _dialogs.Error("导出失败：" + ex.Message);
                StatusText = "导出失败";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void ShowLayoutSummary()
        {
            if (_template == null) return;
            string summary = _printCoordinator.GetLayoutSummary(_template);
            _dialogs.Info(summary, "排版模拟");
        }

        private void Print(bool preview)
        {
            if (!EnsureReadyForOutput()) return;

            int copies = Math.Max(1, _template.PrintSettings.Copies);
            string warning = _printCoordinator.GetPrinterWarning(_template);
            if (!string.IsNullOrWhiteSpace(warning) &&
                !_dialogs.Confirm(warning + "\n\n是否仍要继续？", "打印机提醒"))
            {
                return;
            }

            try
            {
                if (preview)
                {
                    _printCoordinator.Preview(_template, _workspace.Data, copies);
                    StatusText = "已打开打印预览";
                }
                else
                {
                    bool printed = _printCoordinator.Print(_template, _workspace.Data, copies);
                    StatusText = printed ? "已提交打印任务" : "已取消打印";
                }
            }
            catch (Exception ex)
            {
                _dialogs.Error("打印失败：" + ex.Message);
                StatusText = "打印失败";
            }
        }

        private void RefreshPrinterCatalog()
        {
            var options = new List<OptionItem> { new OptionItem(string.Empty, "(系统默认打印机)") };
            string current = _template == null ? string.Empty : _template.PrintSettings.PrinterName;
            foreach (string name in _printerCatalog.GetPrinterNames())
            {
                if (!string.IsNullOrWhiteSpace(name))
                    options.Add(new OptionItem(name, name));
            }
            if (!string.IsNullOrWhiteSpace(current) &&
                options.All(option => !string.Equals(option.Value?.ToString(), current, StringComparison.Ordinal)))
            {
                options.Add(new OptionItem(current, current + "（当前不可用）"));
            }
            PrinterOptions = options;
            RefreshPaperSizes();
        }

        private void RefreshPaperSizes()
        {
            if (_template == null) return;
            string current = _template.PrintSettings.PaperSizeName;
            IReadOnlyList<string> names = _printerCatalog.GetPaperSizeNames(_template.PrintSettings.PrinterName);

            PaperSizeNames.Clear();
            foreach (string name in names)
                PaperSizeNames.Add(name);

            if (!string.IsNullOrWhiteSpace(current) && !PaperSizeNames.Contains(current))
                PaperSizeNames.Add(current);
        }

        private void BrowseImage(LabelElement element)
        {
            var image = element as ImageElement;
            if (image == null) return;
            string path = _dialogs.OpenFile("选择图片", "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件 (*.*)|*.*");
            if (string.IsNullOrWhiteSpace(path)) return;
            image.FilePath = path;
        }
    }
}
