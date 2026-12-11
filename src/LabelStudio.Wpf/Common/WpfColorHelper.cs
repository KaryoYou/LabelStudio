using System;
using System.Globalization;
using System.Windows.Media;

namespace LabelStudio.Presentation.Common
{
    public static class WpfColorHelper
    {
        public static Color Parse(string value, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(value)) return fallback;
            string text = value.Trim();

            if (text.IndexOf(',') >= 0)
            {
                string[] parts = text.Split(',');
                try
                {
                    if (parts.Length == 3)
                    {
                        return Color.FromRgb(ToByte(parts[0]), ToByte(parts[1]), ToByte(parts[2]));
                    }
                    if (parts.Length == 4)
                    {
                        return Color.FromArgb(ToByte(parts[0]), ToByte(parts[1]), ToByte(parts[2]), ToByte(parts[3]));
                    }
                }
                catch
                {
                    return fallback;
                }
            }

            try
            {
                object converted = ColorConverter.ConvertFromString(text);
                if (converted is Color color) return color;
            }
            catch { }
            return fallback;
        }

        public static SolidColorBrush Brush(string value, Color fallback)
        {
            var brush = new SolidColorBrush(Parse(value, fallback));
            brush.Freeze();
            return brush;
        }

        private static byte ToByte(string value)
        {
            return (byte)Math.Max(0, Math.Min(255, double.Parse(value.Trim(), CultureInfo.InvariantCulture)));
        }
    }
}
