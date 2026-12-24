using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using CandyFarm.Models;

namespace CandyFarm.Views.Converters;

public class PlantSeasonColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is PlantDefinition def && def.Seasons.Count > 0)
        {
            var hex = GameData.SeasonTextColor[def.Seasons[0]];
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
        return Brushes.Black;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
