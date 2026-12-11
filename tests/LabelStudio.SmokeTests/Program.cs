using System;
using System.IO;
using LabelStudio.Application.Services;
using LabelStudio.Domain.Services;
using LabelStudio.Infrastructure.Excel;
using LabelStudio.Infrastructure.Exporting;
using LabelStudio.Infrastructure.Printing;
using LabelStudio.Infrastructure.Rendering;
using LabelStudio.Infrastructure.Serialization;

namespace LabelStudio.SmokeTests
{
    internal static class Program
    {
        private static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            try
            {
                Run();
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[FAIL] " + ex);
                return 1;
            }
        }

        private static void Run()
        {
            string root = FindRepositoryRoot();
            string legacyTemplatePath = Path.Combine(root, "samples", "旧版模板_L30物料标识卡.json");
            string excelPath = Path.Combine(root, "samples", "示例打印数据.xlsx");

            var barcodeFactory = new ZXingBarcodeImageFactory();
            var rasterizer = new GdiLabelRasterizer(barcodeFactory);
            var templateService = new LabelTemplateService(new JsonLabelTemplateRepository());
            var dataService = new LabelDataService(new NpoiExcelLabelDataSource());
            var previewService = new LabelPreviewService(rasterizer);
            var exportService = new LabelExportService(new PngLabelExporter(rasterizer));
            var printCoordinator = new LabelPrintCoordinator(new SystemDrawingLabelPrintService(rasterizer));

            if (File.Exists(legacyTemplatePath))
            {
                var legacy = templateService.Load(legacyTemplatePath);
                Console.WriteLine("[OK] 旧版模板加载：" + legacy.Name + " · " +
                    legacy.WidthMm + "×" + legacy.HeightMm + " mm · " +
                    legacy.Elements.Count + " 个元素");
            }
            else
            {
                Console.WriteLine("[SKIP] 未找到旧版示例模板，跳过兼容性加载检查。");
            }

            var template = templateService.Load(Path.Combine(root, "samples", "示例标签模板.json"));
            Console.WriteLine("[OK] 默认模板加载：" + template.Name + " · " +
                template.WidthMm + "×" + template.HeightMm + " mm · " +
                template.Elements.Count + " 个元素");
            Console.WriteLine("     打印设置：" + template.PrintSettings.PrinterName + " / " +
                template.PrintSettings.PaperSizeName + " / " + template.PrintSettings.Copies + " 份");

            string roundTripPath = Path.Combine(Path.GetTempPath(), "qrl-roundtrip.json");
            templateService.Save(template, roundTripPath);
            var reloaded = templateService.Load(roundTripPath);
            if (reloaded.Elements.Count != template.Elements.Count)
                throw new InvalidOperationException("模板保存后重新加载，元素数量不一致。");
            Console.WriteLine("[OK] 模板保存/加载往返：" + reloaded.Elements.Count + " 个元素");

            var data = dataService.Load(excelPath);
            Console.WriteLine("[OK] Excel 读取：" + data.Count + " 行 / " + data.Columns.Count +
                " 列 → " + string.Join(", ", data.Columns));

            string resolved = PlaceholderResolver.Resolve(
                "{品名} · {数量} · {当前日期:yyyy-MM-dd}", data.FirstRow);
            Console.WriteLine("[OK] 占位符解析：" + resolved);

            byte[] previewPng = previewService.RenderPng(template, data.FirstRow, 8);
            string previewPath = Path.Combine(Path.GetTempPath(), "qrl-preview.png");
            File.WriteAllBytes(previewPath, previewPng);
            Console.WriteLine("[OK] 预览渲染：" + previewPng.Length + " 字节 → " + previewPath);

            string exportDirectory = Path.Combine(Path.GetTempPath(), "qrl-export");
            if (Directory.Exists(exportDirectory)) Directory.Delete(exportDirectory, true);
            var exportResult = exportService.ExportPng(template, data, exportDirectory);
            Console.WriteLine("[OK] 批量导出：" + exportResult.Count + " 张 → " + exportResult.OutputDirectory);

            Console.WriteLine("[OK] 排版摘要：" + printCoordinator.GetLayoutSummary(template));
            string warning = printCoordinator.GetPrinterWarning(template);
            Console.WriteLine("[OK] 打印机检查：" + (string.IsNullOrWhiteSpace(warning) ? "正常" : warning));

            LabelSheetFit a4Landscape = LabelSheetLayout.Fit(1169, 827, 358, 204);
            Console.WriteLine("[OK] 排版计算：A4 横向 " + a4Landscape.Columns + " 列 × " +
                a4Landscape.Rows + " 行，共 " + a4Landscape.Capacity + " 个标签");

            LabelSheetFit labelSheet = LabelSheetLayout.Fit(358, 204, 358, 204);
            if (labelSheet.Capacity != 1)
                throw new InvalidOperationException("模板尺寸纸张应只排 1 个标签。");
        }

        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "LabelStudio.slnx")))
                    return directory.FullName;
                directory = directory.Parent;
            }
            throw new DirectoryNotFoundException("未能从输出目录向上找到 LabelStudio.slnx。");
        }
    }
}
