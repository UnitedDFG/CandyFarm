namespace CandyFarm.Models;

/// <summary>
/// Неизменяемое описание вида растения — аналог "рецепта" из ТЗ.
/// Конкретное посаженное растение представлено классом PlantInstance.
/// </summary>
public class PlantDefinition
{
    public required string Name { get; init; }
    public required int GrowthDays { get; init; }      // "Рост"
    public required int SpoilDays { get; init; }        // "Порча"
    public required decimal BasePrice { get; init; }    // "Начальная цена за 1"
    public required decimal SeedPrice { get; init; }     // цена пакета семян (за 5 шт)
    public decimal UnlockPrice { get; init; } = 0;       // 0 = открыто с самого начала
    public required int PincodeDigits { get; init; }
    public required List<Season> Seasons { get; init; }

    public required PlantClass Class { get; init; }
    public required int ClassValue { get; init; }        // "x" из описания класса

    /// <summary>Что именно даёт растение при сборе, если это не оно само (напр. Сиропная яблоня -> Сиропное яблоко).</summary>
    public string? ProducedName { get; init; }

    /// <summary>Открывается в магазине открытий только после улучшения "Продвинутый набор семян".</summary>
    public bool RequiresAdvancedSeeds { get; init; }

    // Особые свойства (см. ТЗ):
    public bool RotBecomesAlchemyItem { get; init; }     // "Гнилой ирисочный томат" и т.п.
    public string? RotItemName { get; init; }
    public int PriceBonusPerSpoilDays { get; init; }     // Сахарно-ватный рогоз: +1 за каждые 2 дня порчи
    public bool IsFestivalExclusive { get; init; }
    public FestivalType FestivalSource { get; init; } = FestivalType.None;

    /// <summary>Название урожая, который попадает на склад и в объявления.</summary>
    public string ItemName => ProducedName ?? Name;

    /// <summary>Сколько раз можно собрать урожай, прежде чем растение исчезнет (у деревьев — x, у остальных — 1).</summary>
    public int MaxHarvests => Class == PlantClass.Tree ? Math.Max(1, ClassValue) : 1;

    public bool IsInSeason(Season s) => Seasons.Contains(s);

    public override string ToString() => Name;
}
