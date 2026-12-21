using System;
using System.Linq;
using System.Windows;
using CandyFarm.Models;

namespace CandyFarm.Views.Behaviors;

// Присоединённое свойство: при смене сезона подменяет словарь ресурсов с цветами (Views/Themes/Seasons/*.xaml)
public static class SeasonTheme
{
    public static readonly DependencyProperty SeasonProperty =
        DependencyProperty.RegisterAttached("Season", typeof(Season), typeof(SeasonTheme),
            new PropertyMetadata(Season.Blossom, OnSeasonChanged));

    public static Season GetSeason(DependencyObject d) => (Season)d.GetValue(SeasonProperty);
    public static void SetSeason(DependencyObject d, Season value) => d.SetValue(SeasonProperty, value);

    private static void OnSeasonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var old = dictionaries.FirstOrDefault(x => x.Source != null && x.Source.OriginalString.Contains("Themes/Seasons/"));
        if (old != null) dictionaries.Remove(old);

        var uri = new Uri($"/Views/Themes/Seasons/{e.NewValue}.xaml", UriKind.Relative);
        dictionaries.Add(new ResourceDictionary { Source = uri });
    }
}
