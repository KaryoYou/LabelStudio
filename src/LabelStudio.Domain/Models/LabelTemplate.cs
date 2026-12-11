using System;
using System.Collections.ObjectModel;
using LabelStudio.Domain.Common;
using LabelStudio.Domain.Services;

namespace LabelStudio.Domain.Models
{
    public class LabelTemplate : ObservableModel
    {
        private string _name = "未命名标签";
        private double _widthMm = 91;
        private double _heightMm = 51.75;
        private int _dpi = 300;
        private CanvasSettings _canvas = new CanvasSettings();
        private PrintSettings _printSettings = new PrintSettings();

        public string Name { get => _name; set => SetProperty(ref _name, value); }

        public double WidthMm
        {
            get => _widthMm;
            set
            {
                if (!SetProperty(ref _widthMm, Math.Max(1, value))) return;
                RaisePropertyChanged(nameof(TemplatePreset));
            }
        }

        public double HeightMm
        {
            get => _heightMm;
            set
            {
                if (!SetProperty(ref _heightMm, Math.Max(1, value))) return;
                RaisePropertyChanged(nameof(TemplatePreset));
            }
        }

        public int Dpi
        {
            get => _dpi;
            set => SetProperty(ref _dpi, value < 72 ? 72 : value);
        }

        public CanvasSettings Canvas { get => _canvas; set => SetProperty(ref _canvas, value ?? new CanvasSettings()); }
        public PrintSettings PrintSettings { get => _printSettings; set => SetProperty(ref _printSettings, value ?? new PrintSettings()); }
        public ObservableCollection<LabelElement> Elements { get; set; } = new ObservableCollection<LabelElement>();

        public string TemplatePreset
        {
            get => TemplatePresets.FindName(WidthMm, HeightMm);
            set
            {
                var preset = TemplatePresets.Find(value);
                if (preset == null || preset.IsCustom) return;
                WidthMm = preset.WidthMm;
                HeightMm = preset.HeightMm;
            }
        }

        public void Normalize()
        {
            if (Elements == null) Elements = new ObservableCollection<LabelElement>();
            if (Canvas == null) Canvas = new CanvasSettings();
            if (PrintSettings == null) PrintSettings = new PrintSettings();
            if (string.IsNullOrWhiteSpace(Name)) Name = "未命名标签";
            if (WidthMm <= 0) WidthMm = 91;
            if (HeightMm <= 0) HeightMm = 51.75;
            if (Dpi < 72) Dpi = 300;
        }
    }
}
