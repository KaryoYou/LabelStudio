using System;
using System.Drawing.Imaging;
using System.IO;
using LabelStudio.Application.Abstractions;
using LabelStudio.Application.Models;
using LabelStudio.Domain.Models;
using LabelStudio.Infrastructure.Rendering;

namespace LabelStudio.Infrastructure.Exporting
{
    public sealed class PngLabelExporter : ILabelExporter
    {
        private readonly GdiLabelRasterizer _rasterizer;

        public PngLabelExporter(GdiLabelRasterizer rasterizer)
        {
            _rasterizer = rasterizer;
        }

        public ExportResult ExportPng(
            LabelTemplate template,
            LabelData data,
            string outputDirectory,
            string fileNamePrefix,
            int dpi)
        {
            if (template == null) throw new ArgumentNullException(nameof(template));
            if (data == null || data.IsEmpty) return new ExportResult(0, outputDirectory);
            if (string.IsNullOrWhiteSpace(outputDirectory)) throw new ArgumentException("输出目录不能为空。", nameof(outputDirectory));

            Directory.CreateDirectory(outputDirectory);
            if (string.IsNullOrWhiteSpace(fileNamePrefix)) fileNamePrefix = "标签";
            if (dpi <= 0) dpi = 300;

            int index = 0;
            foreach (var row in data.Rows)
            {
                using (var bitmap = _rasterizer.RenderBitmap(template, row, dpi))
                {
                    string fileName = fileNamePrefix + "_" + (++index).ToString("D4") + ".png";
                    bitmap.Save(Path.Combine(outputDirectory, fileName), ImageFormat.Png);
                }
            }

            return new ExportResult(index, outputDirectory);
        }
    }
}
