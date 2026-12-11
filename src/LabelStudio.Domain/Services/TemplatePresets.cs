using System;
using System.Collections.Generic;
using System.Linq;

namespace LabelStudio.Domain.Services
{
    public sealed class TemplatePresetDefinition
    {
        public TemplatePresetDefinition(string name, double widthMm, double heightMm, bool isCustom = false)
        {
            Name = name;
            WidthMm = widthMm;
            HeightMm = heightMm;
            IsCustom = isCustom;
        }

        public string Name { get; }
        public double WidthMm { get; }
        public double HeightMm { get; }
        public bool IsCustom { get; }
    }

    public static class TemplatePresets
    {
        public static readonly IReadOnlyList<TemplatePresetDefinition> All = new List<TemplatePresetDefinition>
        {
            new TemplatePresetDefinition("小标签 (40×30 mm)", 40, 30),
            new TemplatePresetDefinition("中标签 (50×30 mm)", 50, 30),
            new TemplatePresetDefinition("吊牌 (60×40 mm)", 60, 40),
            new TemplatePresetDefinition("快递单 (100×150 mm)", 100, 150),
            new TemplatePresetDefinition("方形 (100×100 mm)", 100, 100),
            new TemplatePresetDefinition("A4 纵向 (210×297 mm)", 210, 297),
            new TemplatePresetDefinition("A4 横向 (297×210 mm)", 297, 210),
            new TemplatePresetDefinition("L30 物料标识卡 (91×51.75 mm)", 91, 51.75),
            new TemplatePresetDefinition("自定义", 0, 0, true)
        };

        public static IReadOnlyList<string> Names => All.Select(p => p.Name).ToList();

        public static TemplatePresetDefinition Find(string name)
        {
            return All.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal));
        }

        public static string FindName(double widthMm, double heightMm)
        {
            foreach (var preset in All)
            {
                if (preset.IsCustom) continue;
                if (Math.Abs(preset.WidthMm - widthMm) < 0.05 &&
                    Math.Abs(preset.HeightMm - heightMm) < 0.05)
                {
                    return preset.Name;
                }
            }
            return "自定义";
        }
    }
}
