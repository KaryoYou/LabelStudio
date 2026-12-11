using LabelStudio.Domain.Common;

namespace LabelStudio.Domain.Models
{
    public class CanvasSettings : ObservableModel
    {
        private string _backgroundColor = "64, 64, 64";
        private string _paperColor = "White";
        private bool _showGrid = true;
        private string _gridColor = "232, 232, 232";
        private double _gridMm = 1;
        private double _gridHideBelowPxPerMm = 3.0;
        private bool _showCenterGuides;
        private string _guideColor = "140, 255, 80, 80";
        private string _selectionColor = "DeepSkyBlue";
        private bool _showAllElementBounds = true;
        private bool _snapToGrid = true;
        private bool _wheelZoom = true;
        private bool _wheelZoomRequireCtrl;
        private bool _autoFitOnOpen = true;
        private double _defaultZoomPercent = 100;
        private double _minPxPerMm = 1.0;
        private double _maxPxPerMm = 60.0;
        private double _basePxPerMm = 8.0;

        public string BackgroundColor { get => _backgroundColor; set => SetProperty(ref _backgroundColor, value); }
        public string PaperColor { get => _paperColor; set => SetProperty(ref _paperColor, value); }
        public bool ShowGrid { get => _showGrid; set => SetProperty(ref _showGrid, value); }
        public string GridColor { get => _gridColor; set => SetProperty(ref _gridColor, value); }
        public double GridMm { get => _gridMm; set => SetProperty(ref _gridMm, value); }
        public double GridHideBelowPxPerMm { get => _gridHideBelowPxPerMm; set => SetProperty(ref _gridHideBelowPxPerMm, value); }
        public bool ShowCenterGuides { get => _showCenterGuides; set => SetProperty(ref _showCenterGuides, value); }
        public string GuideColor { get => _guideColor; set => SetProperty(ref _guideColor, value); }
        public string SelectionColor { get => _selectionColor; set => SetProperty(ref _selectionColor, value); }
        public bool ShowAllElementBounds { get => _showAllElementBounds; set => SetProperty(ref _showAllElementBounds, value); }
        public bool SnapToGrid { get => _snapToGrid; set => SetProperty(ref _snapToGrid, value); }
        public bool WheelZoom { get => _wheelZoom; set => SetProperty(ref _wheelZoom, value); }
        public bool WheelZoomRequireCtrl { get => _wheelZoomRequireCtrl; set => SetProperty(ref _wheelZoomRequireCtrl, value); }
        public bool AutoFitOnOpen { get => _autoFitOnOpen; set => SetProperty(ref _autoFitOnOpen, value); }
        public double DefaultZoomPercent { get => _defaultZoomPercent; set => SetProperty(ref _defaultZoomPercent, value); }
        public double MinPxPerMm { get => _minPxPerMm; set => SetProperty(ref _minPxPerMm, value); }
        public double MaxPxPerMm { get => _maxPxPerMm; set => SetProperty(ref _maxPxPerMm, value); }
        public double BasePxPerMm { get => _basePxPerMm; set => SetProperty(ref _basePxPerMm, value); }

        public void ResetToDefault()
        {
            var defaults = new CanvasSettings();
            BackgroundColor = defaults.BackgroundColor;
            PaperColor = defaults.PaperColor;
            ShowGrid = defaults.ShowGrid;
            GridColor = defaults.GridColor;
            GridMm = defaults.GridMm;
            GridHideBelowPxPerMm = defaults.GridHideBelowPxPerMm;
            ShowCenterGuides = defaults.ShowCenterGuides;
            GuideColor = defaults.GuideColor;
            SelectionColor = defaults.SelectionColor;
            ShowAllElementBounds = defaults.ShowAllElementBounds;
            SnapToGrid = defaults.SnapToGrid;
            WheelZoom = defaults.WheelZoom;
            WheelZoomRequireCtrl = defaults.WheelZoomRequireCtrl;
            AutoFitOnOpen = defaults.AutoFitOnOpen;
            DefaultZoomPercent = defaults.DefaultZoomPercent;
            MinPxPerMm = defaults.MinPxPerMm;
            MaxPxPerMm = defaults.MaxPxPerMm;
            BasePxPerMm = defaults.BasePxPerMm;
        }

        public CanvasSettings Clone()
        {
            return (CanvasSettings)MemberwiseClone();
        }
    }
}
