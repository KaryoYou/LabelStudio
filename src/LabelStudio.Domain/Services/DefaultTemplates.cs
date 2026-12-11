using System.Collections.ObjectModel;
using LabelStudio.Domain.Models;

namespace LabelStudio.Domain.Services
{
    public static class DefaultTemplates
    {
        public static LabelTemplate CreateBlank()
        {
            return new LabelTemplate
            {
                Name = "未命名标签",
                WidthMm = 60,
                HeightMm = 40,
                Dpi = 300
            };
        }

        public static LabelTemplate CreateL30Sample()
        {
            var template = new LabelTemplate
            {
                Name = "物料标识卡",
                WidthMm = 91,
                HeightMm = 51.85,
                Dpi = 300,
                Canvas = new CanvasSettings(),
                PrintSettings = new PrintSettings
                {
                    PaperSizeName = "物料标签纸",
                    Orientation = PrintOrientation.Landscape,
                    Copies = 1
                }
            };

            template.Elements = new ObservableCollection<LabelElement>
            {
                Text("XXXXXXXX有限公司", 26, 1, 35, 5, 9, TextHorizontalAlignment.Center),
                Text("{当前日期:yyyy-MM-dd}", 26, 5, 35, 5, 9, TextHorizontalAlignment.Center),
                Text("序号:{序号}", 55, 39, 28, 5, 10, TextHorizontalAlignment.Center),
                new QrCodeElement
                {
                    Data = "{品号}",
                    Name = "二维码",
                    X = 53,
                    Y = 10,
                    W = 30,
                    H = 30,
                    Margin = 0
                },
                Text("品号: {品号}", 0, 9, 51, 5, 10, TextHorizontalAlignment.Near),
                Text("品名: {品名}", 0, 14, 53, 10, 10, TextHorizontalAlignment.Near),
                Text("规格: {规格}", 0, 24, 53, 10, 10, TextHorizontalAlignment.Near),
                Text("数量: {数量}", 0, 34, 53, 5, 10, TextHorizontalAlignment.Near),
                Text("储位: {储位}", 0, 39, 53, 5, 10, TextHorizontalAlignment.Near)
            };

            return template;
        }

        private static TextElement Text(
            string text,
            double x,
            double y,
            double w,
            double h,
            float sizePt,
            TextHorizontalAlignment align)
        {
            return new TextElement
            {
                Text = text,
                X = x,
                Y = y,
                W = w,
                H = h,
                FontSizePt = sizePt,
                HAlign = align,
                VAlign = TextVerticalAlignment.Center,
                AutoWrap = true,
                AutoShrink = true
            };
        }
    }
}
