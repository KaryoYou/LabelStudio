using LabelStudio.Domain.Common;

namespace LabelStudio.Domain.Models
{
    public enum PrintOrientation
    {
        Portrait = 0,
        Landscape = 1
    }

    public class PrintSettings : ObservableModel
    {
        public const string TemplatePaperSize = "(不改变模板尺寸)";
        public const string CustomPaperSize = "(自定义纸张)";

        private string _printerName = string.Empty;
        private string _paperSizeName = TemplatePaperSize;
        private double _customPaperWidthMm = 210;
        private double _customPaperHeightMm = 297;
        private PrintOrientation _orientation = PrintOrientation.Portrait;
        private int _copies = 1;
        private double _marginTop;
        private double _marginBottom;
        private double _marginLeft;
        private double _marginRight;

        public string PrinterName { get => _printerName; set => SetProperty(ref _printerName, value); }
        public string PaperSizeName { get => _paperSizeName; set => SetProperty(ref _paperSizeName, value); }
        public double CustomPaperWidthMm { get => _customPaperWidthMm; set => SetProperty(ref _customPaperWidthMm, value); }
        public double CustomPaperHeightMm { get => _customPaperHeightMm; set => SetProperty(ref _customPaperHeightMm, value); }
        public PrintOrientation Orientation { get => _orientation; set => SetProperty(ref _orientation, value); }
        public int Copies { get => _copies; set => SetProperty(ref _copies, value < 1 ? 1 : value); }
        public double MarginTop { get => _marginTop; set => SetProperty(ref _marginTop, value); }
        public double MarginBottom { get => _marginBottom; set => SetProperty(ref _marginBottom, value); }
        public double MarginLeft { get => _marginLeft; set => SetProperty(ref _marginLeft, value); }
        public double MarginRight { get => _marginRight; set => SetProperty(ref _marginRight, value); }

        public PrintSettings Clone()
        {
            return (PrintSettings)MemberwiseClone();
        }
    }
}
