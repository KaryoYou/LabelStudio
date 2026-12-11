using System.Collections.Generic;
using LabelStudio.Domain.Models;

namespace LabelStudio.Application.Abstractions
{
    public interface ILabelPrintService
    {
        string GetPrinterWarning(LabelTemplate template);
        string GetLayoutSummary(LabelTemplate template);
        void ShowPreview(LabelTemplate template, IReadOnlyList<IReadOnlyDictionary<string, string>> rows, int copies);
        bool Print(LabelTemplate template, IReadOnlyList<IReadOnlyDictionary<string, string>> rows, int copies);
    }
}
