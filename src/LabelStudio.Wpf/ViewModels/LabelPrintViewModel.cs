using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;
using LabelStudio.Application.Abstractions;
using LabelStudio.Application.Models;
using LabelStudio.Application.Services;
using LabelStudio.Domain.Models;
using LabelStudio.Presentation.Common;
using LabelStudio.Presentation.Navigation;
using LabelStudio.Presentation.Services;

namespace LabelStudio.Presentation.ViewModels
{
    public sealed class LabelPrintViewModel : PageViewModel
    {
        private readonly LabelTemplateService _templateService;
        private readonly LabelDataService _dataService;
        private readonly LabelPreviewService _previewService;
        private readonly LabelPrintCoordinator _printCoordinator;
        private readonly IPrinterCatalog _printerCatalog;
        private readonly IDialogService _dialogs;
        private readonly LabelWorkspace _workspace;
        private readonly INavigationService _navigation;

        private DataTable _dataTable;
        private DataView _dataView;
        private string _filterText = string.Empty;
        private ImageSource _previewImage;
        private IReadOnlyList<OptionItem> _printerOptions;
        private bool _isBusy;
        private bool _hasPreview;
        private string _printerWarning = string.Empty;
        private string _layoutSummary = string.Empty;
        private int _filteredCount;
        private bool _refreshingCatalog;
        private string _printerKey;
        private string _paperKey;

        public LabelPrintViewModel(
            LabelTemplateService templateService,
            LabelDataService dataService,
            LabelPreviewService previewService,
            LabelPrintCoordinator printCoordinator,
            IPrinterCatalog printerCatalog,
            IDialogService dialogs,
            LabelWorkspace workspace,
            INavigationService navigation)
        {
            _templateService = templateService;
            _dataService = dataService;
            _previewService = previewService;
            _printCoordinator = printCoordinator;
            _printerCatalog = printerCatalog;
            _dialogs = dialogs;
            _workspace = workspace;
            _navigation = navigation;

            _workspace.PropertyChanged += OnWorkspacePropertyChanged;

            LoadTemplateCommand = new RelayCommand(LoadTemplate);
            LoadDataCommand = new AsyncRelayCommand(LoadDataAsync, () => !IsBusy);
            PreviewCommand = new RelayCommand(() => Print(true), CanPrint);
            PrintCommand = new RelayCommand(() => Print(false), CanPrint);
            OpenDesignerCommand = new RelayCommand(() => _navigation.Navigate(MenuCatalog.Designer));
            ClearFilterCommand = new RelayCommand(() => FilterText = string.Empty);
            RefreshPreviewCommand = new RelayCommand(RenderPreview);

            RefreshFromWorkspace();
        }

        public override string Title => "标签打印";
        public override string Subtitle => "选择模板与数据，预览后直接批量打印";

        public LabelTemplate Template => _workspace.Template;
        public LabelData Data => _workspace.Data;
        public string TemplateName => Template == null ? "未加载模板" : Template.Name;
        public string TemplateSummary => Template == null
            ? "请先加载 JSON 标签模板"
            : string.Format("{0:0.##} × {1:0.##} mm · {2} DPI · {3} 个元素",
                Template.WidthMm, Template.HeightMm, Template.Dpi, Template.Elements.Count);
        public string TemplatePath => string.IsNullOrWhiteSpace(_workspace.TemplatePath) ? "内置示例模板" : _workspace.TemplatePath;
        public string DataPath => string.IsNullOrWhiteSpace(_workspace.DataPath) ? "未加载 Excel" : _workspace.DataPath;
        public int TotalCount => Data == null ? 0 : Data.Count;
        public string FilterCountText => string.Format("{0} / {1} 条", FilteredCount, TotalCount);

        public DataView DataView { get => _dataView; private set => SetProperty(ref _dataView, value); }
        public ImageSource PreviewImage { get => _previewImage; private set => SetProperty(ref _previewImage, value); }
        public bool HasPreview { get => _hasPreview; private set => SetProperty(ref _hasPreview, value); }
        public IReadOnlyList<OptionItem> PrinterOptions { get => _printerOptions; private set => SetProperty(ref _printerOptions, value); }
        public ObservableCollection<string> PaperSizeNames { get; } = new ObservableCollection<string>();
        public string PrinterWarning { get => _printerWarning; private set => SetProperty(ref _printerWarning, value); }
        public string LayoutSummary { get => _layoutSummary; private set => SetProperty(ref _layoutSummary, value); }

        public int FilteredCount
        {
            get => _filteredCount;
            private set
            {
                if (!SetProperty(ref _filteredCount, value)) return;
                RaisePropertyChanged(nameof(FilterCountText));
                RaiseCommandStates();
            }
        }

        public string FilterText
        {
            get => _filterText;
            set
            {
                if (!SetProperty(ref _filterText, value)) return;
                ApplyFilter();
                RenderPreview();
            }
        }

        public string SelectedPrinter
        {
            get => Template == null ? string.Empty : Template.PrintSettings.PrinterName;
            set
            {
                if (value == null) return;
                if (Template == null || _refreshingCatalog) return;
                if (string.Equals(Template.PrintSettings.PrinterName, value, StringComparison.Ordinal)) return;
                Template.PrintSettings.PrinterName = value;
                RaisePropertyChanged();
                RefreshPaperSizes();
                RefreshPrintInfo();
            }
        }

        public string SelectedPaperSize
        {
            get => Template == null ? PrintSettings.TemplatePaperSize : Template.PrintSettings.PaperSizeName;
            set
            {
                if (value == null) return;
                if (Template == null || _refreshingCatalog) return;
                if (string.Equals(Template.PrintSettings.PaperSizeName, value, StringComparison.Ordinal)) return;
                Template.PrintSettings.PaperSizeName = value;
                RaisePropertyChanged();
                RefreshPrintInfo();
            }
        }

        public PrintOrientation Orientation
        {
            get => Template == null ? PrintOrientation.Portrait : Template.PrintSettings.Orientation;
            set
            {
                if (Template == null) return;
                Template.PrintSettings.Orientation = value;
                RaisePropertyChanged();
                RefreshPrintInfo();
            }
        }

        public int Copies
        {
            get => Template == null ? 1 : Math.Max(1, Template.PrintSettings.Copies);
            set
            {
                if (Template == null) return;
                Template.PrintSettings.Copies = Math.Max(1, value);
                RaisePropertyChanged();
            }
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (!SetProperty(ref _isBusy, value)) return;
                RaiseCommandStates();
            }
        }

        public ICommand LoadTemplateCommand { get; }
        public ICommand LoadDataCommand { get; }
        public ICommand PreviewCommand { get; }
        public ICommand PrintCommand { get; }
        public ICommand OpenDesignerCommand { get; }
        public ICommand ClearFilterCommand { get; }
        public ICommand RefreshPreviewCommand { get; }

        public override void OnActivated()
        {
            RefreshFromWorkspace();
        }

        private void LoadTemplate()
        {
            if (Template != null && !_dialogs.Confirm("加载新模板会替换当前工作区中的模板，是否继续？", "加载模板"))
                return;

            string path = _dialogs.OpenFile("打开标签模板", "标签模板 (*.json)|*.json|所有文件 (*.*)|*.*");
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                LabelTemplate template = _templateService.Load(path);
                _workspace.Template = template;
                _workspace.TemplatePath = path;
                RefreshFromWorkspace();
            }
            catch (Exception ex)
            {
                _dialogs.Error("模板加载失败：" + ex.Message);
            }
        }

        private async Task LoadDataAsync()
        {
            string path = _dialogs.OpenFile("加载打印数据", "Excel 文件 (*.xlsx;*.xls;*.xlsm)|*.xlsx;*.xls;*.xlsm|所有文件 (*.*)|*.*");
            if (string.IsNullOrWhiteSpace(path)) return;

            IsBusy = true;
            try
            {
                LabelData data = await Task.Run(() => _dataService.Load(path));
                if (data.IsEmpty)
                {
                    _dialogs.Warning("Excel 中没有读取到有效数据。");
                    return;
                }

                _workspace.Data = data;
                _workspace.DataPath = path;
                RefreshFromWorkspace();
            }
            catch (Exception ex)
            {
                _dialogs.Error("读取 Excel 失败：" + ex.Message);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void RefreshFromWorkspace()
        {
            RaisePropertyChanged(nameof(Template));
            RaisePropertyChanged(nameof(TemplateName));
            RaisePropertyChanged(nameof(TemplateSummary));
            RaisePropertyChanged(nameof(TemplatePath));
            RaisePropertyChanged(nameof(DataPath));
            RaisePropertyChanged(nameof(TotalCount));
            RaisePropertyChanged(nameof(Orientation));
            RaisePropertyChanged(nameof(Copies));

            BuildDataTable();

            _refreshingCatalog = true;
            try
            {
                RefreshPrinterCatalog();
            }
            finally
            {
                _refreshingCatalog = false;
            }

            RaisePropertyChanged(nameof(SelectedPrinter));
            RaisePropertyChanged(nameof(SelectedPaperSize));
            RefreshPrintInfo();
            RenderPreview();
            RaiseCommandStates();
        }

        private void BuildDataTable()
        {
            _dataTable = new DataTable();
            LabelData data = Data;
            if (data != null)
            {
                foreach (string column in data.Columns)
                    _dataTable.Columns.Add(column, typeof(string));

                foreach (IReadOnlyDictionary<string, string> sourceRow in data.Rows)
                {
                    DataRow row = _dataTable.NewRow();
                    foreach (string column in data.Columns)
                    {
                        string value;
                        sourceRow.TryGetValue(column, out value);
                        row[column] = value ?? string.Empty;
                    }
                    _dataTable.Rows.Add(row);
                }
            }

            DataView = _dataTable.DefaultView;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (DataView == null) { FilteredCount = 0; return; }
            try
            {
                DataView.RowFilter = BuildFilter(FilterText);
                FilteredCount = DataView.Count;
            }
            catch
            {
                DataView.RowFilter = string.Empty;
                FilteredCount = DataView.Count;
            }
            RaisePropertyChanged(nameof(FilterCountText));
        }

        private string BuildFilter(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword) || _dataTable == null || _dataTable.Columns.Count == 0)
                return string.Empty;

            string value = keyword.Trim()
                .Replace("'", "''")
                .Replace("[", "[[]")
                .Replace("%", "[%]")
                .Replace("*", "[*]");

            var clauses = new List<string>();
            foreach (DataColumn column in _dataTable.Columns)
            {
                string name = column.ColumnName.Replace("]", "]]");
                clauses.Add("[" + name + "] LIKE '%" + value + "%'");
            }
            return string.Join(" OR ", clauses);
        }

        private void RefreshPrinterCatalog()
        {
            var installed = _printerCatalog.GetPrinterNames()
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToList();
            string current = Template == null ? string.Empty : Template.PrintSettings.PrinterName;
            string key = string.Join("\n", installed);

            bool needsRebuild = PrinterOptions == null || !string.Equals(key, _printerKey, StringComparison.Ordinal);
            if (!needsRebuild && !string.IsNullOrWhiteSpace(current) &&
                PrinterOptions.All(option => !string.Equals(option.Value as string, current, StringComparison.Ordinal)))
            {
                needsRebuild = true;
            }

            if (needsRebuild)
            {
                var options = new List<OptionItem> { new OptionItem(string.Empty, "(系统默认打印机)") };
                foreach (string name in installed)
                    options.Add(new OptionItem(name, name));

                if (!string.IsNullOrWhiteSpace(current) &&
                    options.All(option => !string.Equals(option.Value as string, current, StringComparison.Ordinal)))
                {
                    options.Add(new OptionItem(current, current + "（当前不可用）"));
                }

                PrinterOptions = options;
                _printerKey = key;
            }

            RefreshPaperSizes();
        }

        private void RefreshPaperSizes()
        {
            string printer = SelectedPrinter ?? string.Empty;
            string current = Template == null ? PrintSettings.TemplatePaperSize : Template.PrintSettings.PaperSizeName;
            if (!string.Equals(printer, _paperKey, StringComparison.Ordinal))
            {
                IReadOnlyList<string> names = _printerCatalog.GetPaperSizeNames(printer);
                _refreshingCatalog = true;
                try
                {
                    PaperSizeNames.Clear();
                    foreach (string name in names) PaperSizeNames.Add(name);
                }
                finally
                {
                    _refreshingCatalog = false;
                }
                _paperKey = printer;
            }

            if (!string.IsNullOrWhiteSpace(current) && !PaperSizeNames.Contains(current))
                PaperSizeNames.Add(current);

            RaisePropertyChanged(nameof(SelectedPaperSize));
        }

        private void RefreshPrintInfo()
        {
            if (Template == null)
            {
                PrinterWarning = string.Empty;
                LayoutSummary = string.Empty;
                return;
            }
            PrinterWarning = _printCoordinator.GetPrinterWarning(Template);
            LayoutSummary = _printCoordinator.GetLayoutSummary(Template);
            RenderPreview();
        }

        private void RenderPreview()
        {
            if (Template == null || Data == null || Data.IsEmpty)
            {
                PreviewImage = null;
                HasPreview = false;
                return;
            }

            try
            {
                var row = FirstFilteredRow() ?? Data.FirstRow;
                double maxDimension = Math.Max(Template.WidthMm, Template.HeightMm);
                double pixelsPerMm = Math.Min(10, 720 / Math.Max(1, maxDimension));
                byte[] png = _previewService.RenderPng(Template, row, pixelsPerMm);
                PreviewImage = BitmapImageHelper.FromPng(png);
                HasPreview = PreviewImage != null;
            }
            catch
            {
                PreviewImage = null;
                HasPreview = false;
            }
        }

        private IReadOnlyDictionary<string, string> FirstFilteredRow()
        {
            if (DataView == null || DataView.Count == 0) return null;
            DataRowView view = DataView[0];
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataColumn column in _dataTable.Columns)
                values[column.ColumnName] = view[column.ColumnName]?.ToString() ?? string.Empty;
            return values;
        }

        private void Print(bool preview)
        {
            if (!CanPrint()) return;

            var rows = GetFilteredRows();
            if (rows.Count == 0)
            {
                _dialogs.Warning("当前筛选结果没有可打印的数据。");
                return;
            }

            if (!string.IsNullOrWhiteSpace(PrinterWarning) &&
                !_dialogs.Confirm(PrinterWarning + "\n\n是否仍要继续？", "打印机提醒"))
            {
                return;
            }

            try
            {
                var data = new LabelData(Data.Columns, rows);
                if (preview) _printCoordinator.Preview(Template, data, Copies);
                else _printCoordinator.Print(Template, data, Copies);
            }
            catch (Exception ex)
            {
                _dialogs.Error("打印失败：" + ex.Message);
            }
        }

        private List<IReadOnlyDictionary<string, string>> GetFilteredRows()
        {
            var result = new List<IReadOnlyDictionary<string, string>>();
            if (DataView == null) return result;
            foreach (DataRowView view in DataView)
            {
                var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (DataColumn column in _dataTable.Columns)
                    values[column.ColumnName] = view[column.ColumnName]?.ToString() ?? string.Empty;
                result.Add(values);
            }
            return result;
        }

        private bool CanPrint()
        {
            return Template != null && Data != null && !Data.IsEmpty && FilteredCount > 0;
        }

        private void RaiseCommandStates()
        {
            var preview = PreviewCommand as RelayCommand;
            if (preview != null) preview.RaiseCanExecuteChanged();
            var print = PrintCommand as RelayCommand;
            if (print != null) print.RaiseCanExecuteChanged();
            var loadData = LoadDataCommand as AsyncRelayCommand;
            if (loadData != null) loadData.RaiseCanExecuteChanged();
        }

        private void OnWorkspacePropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LabelWorkspace.Template) || e.PropertyName == nameof(LabelWorkspace.Data))
                RefreshFromWorkspace();
        }
    }
}
