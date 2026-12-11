using LabelStudio.Application.Models;
using LabelStudio.Domain.Models;

namespace LabelStudio.Application.Abstractions
{
    public interface ILabelExporter
    {
        ExportResult ExportPng(
            LabelTemplate template,
            LabelData data,
            string outputDirectory,
            string fileNamePrefix,
            int dpi);
    }
}
