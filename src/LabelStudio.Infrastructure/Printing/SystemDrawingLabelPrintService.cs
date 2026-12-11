using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Windows.Forms;
using LabelStudio.Application.Abstractions;
using LabelStudio.Domain.Models;
using LabelStudio.Domain.Services;
using LabelStudio.Infrastructure.Rendering;

namespace LabelStudio.Infrastructure.Printing
{
    public sealed class SystemDrawingLabelPrintService : ILabelPrintService
    {
        private readonly GdiLabelRasterizer _rasterizer;

        public SystemDrawingLabelPrintService(GdiLabelRasterizer rasterizer)
        {
            _rasterizer = rasterizer;
        }

        public string GetPrinterWarning(LabelTemplate template)
        {
            if (template == null) return "尚未加载标签模板。";
            try
            {
                using (var session = new PrintSession(_rasterizer, template, Array.Empty<IReadOnlyDictionary<string, string>>(), 1))
                {
                    return session.PrinterWarning;
                }
            }
            catch (Exception ex)
            {
                return "打印机检查失败：" + ex.Message;
            }
        }

        public string GetLayoutSummary(LabelTemplate template)
        {
            if (template == null) return string.Empty;
            try
            {
                using (var session = new PrintSession(_rasterizer, template, Array.Empty<IReadOnlyDictionary<string, string>>(), 1))
                {
                    return session.BuildLayoutSummary();
                }
            }
            catch (Exception ex)
            {
                return "排版模拟失败：" + ex.Message;
            }
        }

        public void ShowPreview(
            LabelTemplate template,
            IReadOnlyList<IReadOnlyDictionary<string, string>> rows,
            int copies)
        {
            using (var session = new PrintSession(_rasterizer, template, rows, copies))
            using (var preview = new PrintPreviewDialog
            {
                Document = session.Document,
                WindowState = FormWindowState.Maximized,
                UseAntiAlias = true
            })
            {
                preview.ShowDialog();
            }
        }

        public bool Print(
            LabelTemplate template,
            IReadOnlyList<IReadOnlyDictionary<string, string>> rows,
            int copies)
        {
            using (var session = new PrintSession(_rasterizer, template, rows, copies))
            using (var dialog = new PrintDialog
            {
                Document = session.Document,
                UseEXDialog = true
            })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return false;
                session.Document.Print();
                return true;
            }
        }

        private sealed class PrintSession : IDisposable
        {
            private readonly GdiLabelRasterizer _rasterizer;
            private readonly LabelTemplate _template;
            private readonly IReadOnlyList<IReadOnlyDictionary<string, string>> _rows;
            private readonly int _copies;
            private readonly int _labelWidth100;
            private readonly int _labelHeight100;
            private readonly bool _landscape;
            private Queue<IReadOnlyDictionary<string, string>> _queue;

            public PrintSession(
                GdiLabelRasterizer rasterizer,
                LabelTemplate template,
                IReadOnlyList<IReadOnlyDictionary<string, string>> rows,
                int copies)
            {
                _rasterizer = rasterizer;
                _template = template ?? throw new ArgumentNullException(nameof(template));
                _rows = rows ?? Array.Empty<IReadOnlyDictionary<string, string>>();
                _copies = Math.Max(1, copies);

                Document = new PrintDocument
                {
                    DocumentName = string.IsNullOrWhiteSpace(template.Name) ? "标签打印" : template.Name
                };
                Document.BeginPrint += OnBeginPrint;
                Document.QueryPageSettings += OnQueryPageSettings;
                Document.PrintPage += OnPrintPage;

                _labelWidth100 = Math.Max(1, (int)Math.Round(template.WidthMm / 25.4 * 100));
                _labelHeight100 = Math.Max(1, (int)Math.Round(template.HeightMm / 25.4 * 100));
                _landscape = ApplySettings(template);
            }

            public PrintDocument Document { get; }
            public string PrinterWarning { get; private set; }

            public string BuildLayoutSummary()
            {
                PageSettings page = Document.DefaultPageSettings;
                double paperWidthMm = page.PaperSize.Width / 100.0 * 25.4;
                double paperHeightMm = page.PaperSize.Height / 100.0 * 25.4;
                if (page.Landscape)
                {
                    double temp = paperWidthMm;
                    paperWidthMm = paperHeightMm;
                    paperHeightMm = temp;
                }

                int pageWidth = page.Landscape ? page.PaperSize.Height : page.PaperSize.Width;
                int pageHeight = page.Landscape ? page.PaperSize.Width : page.PaperSize.Height;
                int printableWidth = Math.Max(1, pageWidth - page.Margins.Left - page.Margins.Right);
                int printableHeight = Math.Max(1, pageHeight - page.Margins.Top - page.Margins.Bottom);
                LabelSheetFit fit = LabelSheetLayout.Fit(printableWidth, printableHeight, _labelWidth100, _labelHeight100);
                return string.Format(
                    "打印机：{0}\r\n纸张：{1}（{2}）\r\n纸张尺寸：{3:F1} × {4:F1} mm\r\n标签尺寸：{5:F2} × {6:F2} mm\r\n每页可排：{7} 列 × {8} 行，共 {9} 个标签",
                    string.IsNullOrWhiteSpace(Document.PrinterSettings.PrinterName) ? "系统默认打印机" : Document.PrinterSettings.PrinterName,
                    page.PaperSize.PaperName,
                    page.Landscape ? "横向" : "纵向",
                    paperWidthMm,
                    paperHeightMm,
                    _template.WidthMm,
                    _template.HeightMm,
                    fit.Columns,
                    fit.Rows,
                    fit.Capacity);
            }

            private bool ApplySettings(LabelTemplate template)
            {
                PrintSettings settings = template.PrintSettings ?? new PrintSettings();

                if (!string.IsNullOrWhiteSpace(settings.PrinterName))
                {
                    try
                    {
                        Document.PrinterSettings.PrinterName = settings.PrinterName;
                        if (!Document.PrinterSettings.IsValid)
                            SwitchToFallbackPrinter(settings.PrinterName);
                    }
                    catch
                    {
                        SwitchToFallbackPrinter(settings.PrinterName);
                    }
                }

                Document.DefaultPageSettings.Margins = new Margins(
                    MmToHundredths(settings.MarginLeft),
                    MmToHundredths(settings.MarginRight),
                    MmToHundredths(settings.MarginTop),
                    MmToHundredths(settings.MarginBottom));

                if (settings.PaperSizeName == PrintSettings.CustomPaperSize)
                {
                    int width = Math.Max(1, MmToHundredths(settings.CustomPaperWidthMm));
                    int height = Math.Max(1, MmToHundredths(settings.CustomPaperHeightMm));
                    Document.DefaultPageSettings.PaperSize = new PaperSize(
                        "自定义纸张",
                        Math.Min(width, height),
                        Math.Max(width, height));
                    bool customLandscape = settings.Orientation == PrintOrientation.Landscape;
                    Document.DefaultPageSettings.Landscape = customLandscape;
                    return customLandscape;
                }

                if (!string.IsNullOrWhiteSpace(settings.PaperSizeName) &&
                    settings.PaperSizeName != PrintSettings.TemplatePaperSize)
                {
                    foreach (PaperSize paper in Document.PrinterSettings.PaperSizes)
                    {
                        if (!string.Equals(paper.PaperName, settings.PaperSizeName, StringComparison.Ordinal)) continue;
                        Document.DefaultPageSettings.PaperSize = paper;
                        Document.DefaultPageSettings.Landscape = settings.Orientation == PrintOrientation.Landscape;
                        return settings.Orientation == PrintOrientation.Landscape;
                    }
                }

                bool landscape = _labelWidth100 > _labelHeight100;
                Document.DefaultPageSettings.PaperSize = new PaperSize(
                    "模板尺寸",
                    Math.Min(_labelWidth100, _labelHeight100),
                    Math.Max(_labelWidth100, _labelHeight100));
                Document.DefaultPageSettings.Landscape = landscape;
                return landscape;
            }

            private void SwitchToFallbackPrinter(string configuredName)
            {
                string fallback = new PrinterSettings().PrinterName;
                if (string.IsNullOrWhiteSpace(fallback))
                {
                    PrinterWarning = string.Format("模板指定的打印机“{0}”当前不可用，请连接打印机后再试。", configuredName);
                    return;
                }

                Document.PrinterSettings.PrinterName = fallback;
                PrinterWarning = string.Format("模板指定的打印机“{0}”当前不可用，将改用“{1}”。", configuredName, fallback);
            }

            private void OnBeginPrint(object sender, PrintEventArgs e)
            {
                _queue = new Queue<IReadOnlyDictionary<string, string>>(_rows.Count * _copies);
                foreach (var row in _rows)
                {
                    for (int i = 0; i < _copies; i++) _queue.Enqueue(row);
                }
            }

            private void OnQueryPageSettings(object sender, QueryPageSettingsEventArgs e)
            {
                e.PageSettings.Landscape = _landscape;
            }

            private void OnPrintPage(object sender, PrintPageEventArgs e)
            {
                if (_queue == null || _queue.Count == 0) return;

                e.Graphics.PageUnit = GraphicsUnit.Display;
                Rectangle drawArea = e.MarginBounds;
                if (drawArea.Width <= 0 || drawArea.Height <= 0) drawArea = e.PageBounds;

                LabelSheetFit fit = LabelSheetLayout.Fit(drawArea.Width, drawArea.Height, _labelWidth100, _labelHeight100);
                int columns = fit.Columns;
                int rows = fit.Rows;

                for (int rowIndex = 0; rowIndex < rows; rowIndex++)
                {
                    for (int column = 0; column < columns; column++)
                    {
                        if (_queue.Count == 0) break;

                        var data = _queue.Dequeue();
                        int x = drawArea.Left + column * _labelWidth100;
                        int y = drawArea.Top + rowIndex * _labelHeight100;

                        using (Bitmap bitmap = _rasterizer.RenderBitmap(_template, data, _template.Dpi))
                        {
                            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                            e.Graphics.CompositingMode = CompositingMode.SourceOver;
                            e.Graphics.DrawImage(bitmap, new Rectangle(x, y, _labelWidth100, _labelHeight100));
                        }
                    }
                    if (_queue.Count == 0) break;
                }

                e.HasMorePages = _queue.Count > 0;
            }

            private static int MmToHundredths(double millimeters)
            {
                return Math.Max(0, (int)Math.Round(millimeters / 25.4 * 100));
            }

            public void Dispose()
            {
                Document.BeginPrint -= OnBeginPrint;
                Document.QueryPageSettings -= OnQueryPageSettings;
                Document.PrintPage -= OnPrintPage;
                Document.Dispose();
            }
        }
    }
}
