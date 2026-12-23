using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CandyFarm.Models;

namespace CandyFarm.ViewModels;

// Данные для окна справочника (растения или сорняки)
public class ReferenceViewModel
{
    public string Title { get; }
    public double Width { get; }
    public IEnumerable Rows { get; }

    private ReferenceViewModel(string title, double width, IEnumerable rows)
    {
        Title = title;
        Width = width;
        Rows = rows;
    }

    public static ReferenceViewModel Plants()
    {
        var rows = GameData.BasePlants.Concat(GameData.FestivalPlants).Select(p => new PlantRefRow
        {
            Название = p.Name,
            Класс = $"{GameData.PlantClassNames[p.Class]}, {p.ClassValue}",
            Особенность = GameData.DescribeClass(p),
            Сезон = string.Join(", ", p.Seasons.Select(s => GameData.SeasonNames[s])),
            Рост = p.GrowthDays,
            Порча = p.SpoilDays,
            Цена = p.BasePrice,
            ЦенаСемян = p.SeedPrice,
            ЦенаОткрытия = p.UnlockPrice,
            Пинкод = p.PincodeDigits,
            Получаемое = p.ProducedName ?? "",
            Открытие = p.IsFestivalExclusive ? "фестиваль" : (p.RequiresAdvancedSeeds ? "Продвинутый набор семян" : ""),
        }).ToList();
        return new ReferenceViewModel("Справочник растений", 1200, rows);
    }

    public static ReferenceViewModel Weeds()
    {
        var rows = GameData.Weeds.Select(w => new WeedRefRow
        {
            Название = w.Name,
            Сезон = GameData.SeasonNames[w.Season],
            Эффекты = string.Join(" + ", w.Effects.Select(e => DescribeEffect(e, w))),
            Шанс = $"{w.ChancePercent}%",
            ДнейОчистки = w.HandClearDays,
            СГода = w.MinYear,
        }).ToList();
        return new ReferenceViewModel("Справочник сорняков", 1000, rows);
    }

    private static string DescribeEffect(WeedEffectType e, WeedDefinition w) => e switch
    {
        WeedEffectType.SpeedSpoilSelf => $"ускоряет порчу растения на {w.Magnitude}",
        WeedEffectType.SpeedSpoilAll => $"ускоряет порчу всех растений на {w.Magnitude}",
        WeedEffectType.ReducePrice => $"уменьшает цену растения на {w.Magnitude}",
        WeedEffectType.ExtendGrowth => $"продлевает рост на {w.Magnitude}",
        WeedEffectType.BlockHarvest => "блокирует сбор",
        WeedEffectType.Destroy => "уничтожает растение",
        WeedEffectType.SpoilOnMature => "растение сразу портится, когда вырастает",
        WeedEffectType.Spread => $"{w.SpreadChancePercent}% в конце дня перебраться на соседнюю грядку",
        WeedEffectType.AppearsOnRandomBeds => $"также появляется на {w.ExtraBeds} случайных грядках (даже пустых)",
        _ => e.ToString()
    };

    // Имена свойств специально на русском — так они читаются в авто-сгенерированных заголовках DataGrid.
    public class PlantRefRow
    {
        public string Название { get; set; } = "";
        public string Класс { get; set; } = "";
        public string Особенность { get; set; } = "";
        public string Сезон { get; set; } = "";
        public int Рост { get; set; }
        public int Порча { get; set; }
        public decimal Цена { get; set; }
        public decimal ЦенаСемян { get; set; }
        public decimal ЦенаОткрытия { get; set; }
        public int Пинкод { get; set; }
        public string Получаемое { get; set; } = "";
        public string Открытие { get; set; } = "";
    }

    public class WeedRefRow
    {
        public string Название { get; set; } = "";
        public string Сезон { get; set; } = "";
        public string Эффекты { get; set; } = "";
        public string Шанс { get; set; } = "";
        public int ДнейОчистки { get; set; }
        public int СГода { get; set; }
    }
}
