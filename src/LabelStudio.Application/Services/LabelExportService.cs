using LabelStudio.Application.Abstractions;
using LabelStudio.Application.Models;
using LabelStudio.Domain.Models;

namespace LabelStudio.Application.Services
{
    public sealed class LabelExportService
    {
        private readonly ILabelExporter _exporter;

        public LabelExportService(ILabelExporter exporter)
        {
            _exporter = exporter;
        }

        public ExportResult ExportPng(
            LabelTemplate template,
            LabelData data,
            string outputDirectory,
            string fileNamePrefix = "标签",
            int? dpi = null)
        {
            return _exporter.ExportPng(template, data, outputDirectory, fileNamePrefix, dpi ?? template.Dpi);
        }
    }
}
