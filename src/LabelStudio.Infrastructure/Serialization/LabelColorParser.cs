using System;
using System.Drawing;
using System.Globalization;

namespace LabelStudio.Infrastructure.Serialization
{
    public static class LabelColorParser
    {
        public static Color Parse(string value, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(value)) return fallback;

            string text = value.Trim();
            if (text.StartsWith("#", StringComparison.Ordinal))
            {
                try { return ColorTranslator.FromHtml(text); }
                catch { return fallback; }
            }

            if (text.IndexOf(',') >= 0)
            {
                string[] parts = text.Split(',');
                try
                {
                    if (parts.Length == 3)
                    {
                        return Color.FromArgb(
                            ToByte(parts[0]),
                            ToByte(parts[1]),
                            ToByte(parts[2]));
                    }
                    if (parts.Length == 4)
                    {
                        return Color.FromArgb(
                            ToByte(parts[0]),
                            ToByte(parts[1]),
                            ToByte(parts[2]),
                            ToByte(parts[3]));
                    }
                }
                catch
                {
                    return fallback;
                }
            }

            Color named = Color.FromName(text);
            if (named.A == 0 && !string.Equals(text, "Transparent", StringComparison.OrdinalIgnoreCase))
                return fallback;
            return named;
        }

        private static int ToByte(string value)
        {
            return (int)Math.Max(0, Math.Min(255, double.Parse(value.Trim(), CultureInfo.InvariantCulture)));
        }
    }
}
