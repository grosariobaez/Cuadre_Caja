using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Cuadre.Core;

namespace Cuadre.Wpf;

public class DiferenciaColorConverter : IValueConverter
{
    public static readonly DiferenciaColorConverter Instance = new();
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not TipoDiferencia td)
            return Brushes.Black;

        return td switch
        {
            TipoDiferencia.Ninguna => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#006400")),
            TipoDiferencia.Sobrante => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#006400")),
            TipoDiferencia.Faltante => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8B0000")),
            _ => Brushes.Black,
        };
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

public class NullToVisibilityConverter : IValueConverter
{
    public static readonly NullToVisibilityConverter Instance = new();
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value != null ? Visibility.Visible : Visibility.Collapsed;
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}
