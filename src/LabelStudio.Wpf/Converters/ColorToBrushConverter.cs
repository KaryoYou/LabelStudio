using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using LabelStudio.Presentation.Common;

namespace LabelStudio.Presentation.Converters
{
    public sealed class ColorToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return WpfColorHelper.Brush(value as string, Colors.Transparent);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is SolidColorBrush brush) return brush.Color.ToString();
            return "White";
        }
    }
}
