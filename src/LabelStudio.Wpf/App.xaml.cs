using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using LabelStudio.Application.Services;
using LabelStudio.Domain.Models;
using LabelStudio.Infrastructure.Excel;
using LabelStudio.Infrastructure.Exporting;
using LabelStudio.Infrastructure.Printing;
using LabelStudio.Infrastructure.Rendering;
using LabelStudio.Infrastructure.Serialization;
using LabelStudio.Presentation.Navigation;
using LabelStudio.Presentation.Services;
using LabelStudio.Presentation.ViewModels;
using LabelStudio.Presentation.Views;

namespace LabelStudio.Presentation
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += OnDispatcherUnhandledException;

            var templateRepository = new JsonLabelTemplateRepository();
            var barcodeFactory = new ZXingBarcodeImageFactory();
            var rasterizer = new GdiLabelRasterizer(barcodeFactory);
            var excelSource = new NpoiExcelLabelDataSource();
            var exporter = new PngLabelExporter(rasterizer);
            var printService = new SystemDrawingLabelPrintService(rasterizer);
            var printerCatalog = new PrinterCatalogService();

            var templateService = new LabelTemplateService(templateRepository);
            var dataService = new LabelDataService(excelSource);
            var previewService = new LabelPreviewService(rasterizer);
            var exportService = new LabelExportService(exporter);
            var printCoordinator = new LabelPrintCoordinator(printService);
            var dialogs = new WpfDialogService();

            var workspace = new LabelWorkspace();
            string templateArgument = e.Args.FirstOrDefault(IsTemplateFile);
            string dataArgument = e.Args.FirstOrDefault(IsDataFile);

            if (!string.IsNullOrWhiteSpace(templateArgument) && File.Exists(templateArgument))
            {
                try
                {
                    workspace.Template = templateService.Load(templateArgument);
                    workspace.TemplatePath = templateArgument;
                }
                catch
                {
                    workspace.Template = templateService.CreateSample();
                    templateArgument = null;
                }
            }
            else
            {
                workspace.Template = LoadDefaultTemplate(templateService);
            }

            if (!string.IsNullOrWhiteSpace(dataArgument) && File.Exists(dataArgument))
            {
                try
                {
                    workspace.Data = dataService.Load(dataArgument);
                    workspace.DataPath = dataArgument;
                }
                catch
                {
                    workspace.Data = null;
                    workspace.DataPath = null;
                }
            }

            var navigation = new NavigationService();
            var home = new HomeViewModel(navigation, workspace);
            var designer = new LabelDesignerViewModel(
                templateService,
                dataService,
                exportService,
                printCoordinator,
                printerCatalog,
                dialogs,
                barcodeFactory,
                workspace,
                navigation);
            var printer = new LabelPrintViewModel(
                templateService,
                dataService,
                previewService,
                printCoordinator,
                printerCatalog,
                dialogs,
                workspace,
                navigation);

            navigation.Register(MenuCatalog.Home, () => home);
            navigation.Register(MenuCatalog.Designer, () => designer);
            navigation.Register(MenuCatalog.Printer, () => printer);
            navigation.Navigate(string.IsNullOrWhiteSpace(templateArgument) ? MenuCatalog.Home : MenuCatalog.Designer);

            var shell = new ShellViewModel(navigation);
            var window = new Overview
            {
                DataContext = shell
            };
            MainWindow = window;
            window.Show();
        }

        private static bool IsTemplateFile(string path)
        {
            return !string.IsNullOrWhiteSpace(path) &&
                string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase);
        }

        private static LabelTemplate LoadDefaultTemplate(LabelTemplateService templateService)
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates", "示例标签模板.json");
            if (File.Exists(path))
            {
                try { return templateService.Load(path); }
                catch { }
            }
            return templateService.CreateSample();
        }

        private static bool IsDataFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            string extension = Path.GetExtension(path);
            return string.Equals(extension, ".xlsx", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(extension, ".xls", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(extension, ".xlsm", StringComparison.OrdinalIgnoreCase);
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                "程序遇到未处理的错误：\n\n" + e.Exception.Message,
                "LabelStudio",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
