using LabelStudio.Application.Abstractions;
using LabelStudio.Application.Models;
using LabelStudio.Domain.Models;

namespace LabelStudio.Application.Services
{
    public sealed class LabelPrintCoordinator
    {
        private readonly ILabelPrintService _printService;

        public LabelPrintCoordinator(ILabelPrintService printService)
        {
            _printService = printService;
        }

        public string GetPrinterWarning(LabelTemplate template) => _printService.GetPrinterWarning(template);
        public string GetLayoutSummary(LabelTemplate template) => _printService.GetLayoutSummary(template);

        public void Preview(LabelTemplate template, LabelData data, int copies)
        {
            if (data == null || data.IsEmpty) return;
            _printService.ShowPreview(template, data.Rows, copies);
        }

        public bool Print(LabelTemplate template, LabelData data, int copies)
        {
            if (data == null || data.IsEmpty) return false;
            return _printService.Print(template, data.Rows, copies);
        }
    }
}
