using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PandaPad.Views;

/// <summary>
/// Visible when the value is true (or, with <see cref="Invert"/>, when it's false).
/// Null counts as false, so it also works as "visible when set".
/// </summary>
public sealed class VisibleWhen : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var on = value is bool b ? b : value is not null;
        return on != Invert ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
