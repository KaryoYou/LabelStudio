using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LabelStudio.Domain.Services
{
    public static class PlaceholderResolver
    {
        private static readonly Regex Pattern = new Regex(@"\{([^{}]+)\}", RegexOptions.Compiled);

        public static string Resolve(string template, IReadOnlyDictionary<string, string> data)
        {
            if (string.IsNullOrWhiteSpace(template)) return template ?? string.Empty;

            return Pattern.Replace(template, match =>
            {
                string key = match.Groups[1].Value.Trim();
                string format = null;

                int colonIndex = key.IndexOf(':');
                if (colonIndex > 0)
                {
                    format = key.Substring(colonIndex + 1);
                    key = key.Substring(0, colonIndex).Trim();
                }

                if (key == "当前日期" || key == "当前时间" || key.Equals("Today", StringComparison.OrdinalIgnoreCase) ||
                    key.Equals("Now", StringComparison.OrdinalIgnoreCase))
                {
                    DateTime now = DateTime.Now;
                    if (!string.IsNullOrWhiteSpace(format))
                    {
                        try { return now.ToString(format, CultureInfo.CurrentCulture); }
                        catch { }
                    }
                    return key == "当前日期" || key.Equals("Today", StringComparison.OrdinalIgnoreCase)
                        ? now.ToString("yyyy-MM-dd")
                        : now.ToString("yyyy-MM-dd HH:mm:ss");
                }

                string value;
                if (data == null || !data.TryGetValue(key, out value) || string.IsNullOrWhiteSpace(value))
                    return string.Empty;

                if (!string.IsNullOrWhiteSpace(format))
                {
                    DateTime date;
                    if (DateTime.TryParse(value, out date))
                    {
                        try { return date.ToString(format, CultureInfo.CurrentCulture); }
                        catch { }
                    }

                    double number;
                    if (double.TryParse(value, NumberStyles.Any, CultureInfo.CurrentCulture, out number))
                    {
                        try { return number.ToString(format, CultureInfo.CurrentCulture); }
                        catch { }
                    }
                }

                return value;
            });
        }
    }
}
