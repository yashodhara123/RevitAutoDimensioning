using System.Globalization;
using System.Windows.Data;
using WinVisibility = System.Windows.Visibility;

namespace RevitAutoDimensioningTool.Views.Converters;

[ValueConversion(typeof(bool), typeof(WinVisibility))]
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var isVisible = value is bool b && b;
        if (Invert) isVisible = !isVisible;
        return isVisible ? WinVisibility.Visible : WinVisibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is WinVisibility v && v == WinVisibility.Visible;
}
