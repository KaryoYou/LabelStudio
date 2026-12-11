using System.Collections.Generic;
using LabelStudio.Domain.Models;
using LabelStudio.Domain.Services;

namespace LabelStudio.Presentation.Common
{
    public static class UiOptions
    {
        public static IReadOnlyList<string> TemplatePresetNames => TemplatePresets.Names;

        public static IReadOnlyList<OptionItem> HorizontalAlignments { get; } = new[]
        {
            new OptionItem(TextHorizontalAlignment.Near, "左对齐"),
            new OptionItem(TextHorizontalAlignment.Center, "水平居中"),
            new OptionItem(TextHorizontalAlignment.Far, "右对齐")
        };

        public static IReadOnlyList<OptionItem> VerticalAlignments { get; } = new[]
        {
            new OptionItem(TextVerticalAlignment.Near, "顶部对齐"),
            new OptionItem(TextVerticalAlignment.Center, "垂直居中"),
            new OptionItem(TextVerticalAlignment.Far, "底部对齐")
        };

        public static IReadOnlyList<string> BarcodeFormats { get; } = new[]
        {
            "CODE_128",
            "CODE_39",
            "EAN_13",
            "EAN_8",
            "UPC_A",
            "ITF",
            "CODABAR",
            "PDF_417"
        };

        public static IReadOnlyList<OptionItem> PrintOrientations { get; } = new[]
        {
            new OptionItem(PrintOrientation.Portrait, "纵向"),
            new OptionItem(PrintOrientation.Landscape, "横向")
        };

        public static IReadOnlyList<string> RotationAngles { get; } = new[] { "0", "90", "180", "270" };

        public static IReadOnlyList<string> CommonColors { get; } = new[]
        {
            "Black", "White", "Red", "Orange", "Green", "Blue", "DeepSkyBlue", "Gray", "LightGray", "#1E293B"
        };
    }
}
