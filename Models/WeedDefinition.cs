namespace CandyFarm.Models;

public class WeedDefinition
{
    public required string Name { get; init; }
    public required List<WeedEffectType> Effects { get; init; }
    public required Season Season { get; init; }
    public required double ChancePercent { get; init; }
    public required int HandClearDays { get; init; }
    public int Magnitude { get; init; } = 1; // сила эффекта (дни порчи / уменьшение цены / дни роста)

    /// <summary>Номер года (считая с 1), начиная с которого сорняк может появляться.</summary>
    public int MinYear { get; init; } = 1;

    /// <summary>Для AppearsOnRandomBeds: на скольких дополнительных случайных грядках появляется.</summary>
    public int ExtraBeds { get; init; }

    /// <summary>Форма имени в творительном падеже для сообщения "Растение съедено ...". По умолчанию — как Name.</summary>
    public string? InstrumentalName { get; init; }

    /// <summary>Для Spread: шанс (в %) распространиться на соседнюю грядку в конце дня.</summary>
    public double SpreadChancePercent { get; init; }

    public bool HasEffect(WeedEffectType effect) => Effects.Contains(effect);

    public override string ToString() => Name;
}
