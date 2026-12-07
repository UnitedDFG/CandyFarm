using System.Windows;
using CandyFarm.Models;

namespace CandyFarm.Views.Behaviors;

public static class SeasonTheme
{
    public static readonly DependencyProperty SeasonProperty =
        DependencyProperty.RegisterAttached("Season", typeof(Season), typeof(SeasonTheme),
            new PropertyMetadata(Season.Blossom, OnSeasonChanged));

    public static Season GetSeason(DependencyObject d) => (Season)d.GetValue(SeasonProperty);

    public static void SetSeason(DependencyObject d, Season value) => d.SetValue(SeasonProperty, value);

    private static void OnSeasonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var season = (Season)e.NewValue;
        var uri = new Uri($"Views/Themes/{season}.xaml", UriKind.Relative);

        var dictionaries = Application.Current.Resources.MergedDictionaries;
        dictionaries.Clear();
        dictionaries.Add(new ResourceDictionary { Source = uri });
    }
}
