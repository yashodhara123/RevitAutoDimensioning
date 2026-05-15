using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using RevitAutoDimensioningTool.Models;
using WinColor = System.Windows.Media.Color;

namespace RevitAutoDimensioningTool.Views.Converters;

[ValueConversion(typeof(LogLevel), typeof(Brush))]
public sealed class LogLevelToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is LogLevel level ? level switch
        {
            LogLevel.Warning => new SolidColorBrush(WinColor.FromRgb(0xE6, 0x8A, 0x00)),
            LogLevel.Error   => new SolidColorBrush(WinColor.FromRgb(0xC0, 0x39, 0x2B)),
            _                => new SolidColorBrush(WinColor.FromRgb(0x55, 0x55, 0x55))
        } : Brushes.Gray;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
