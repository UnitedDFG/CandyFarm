using System.Collections.Generic;
using System.Linq;

namespace CandyFarm.Models;

public class MarketOrder
{
    public required string PlantName { get; init; }
    public required int Quantity { get; init; }
    public required decimal Reward { get; init; }
    public bool IsRitual { get; init; } // ритуальное объявление фестиваля "Солнцестояние"
    public bool IsFoodBattleBonus { get; init; } // крупное доп. объявление "Пищевого побоища" — исчезает с концом фестиваля
    public string? ExtraItemName { get; init; } // дополнительно требует 1x изготовленный товар (Вафельный набор и т.п.)
    public int DayCreated { get; init; }

    /// <summary>Заполняется только для ритуального объявления: имя растения -> требуемое количество (несколько видов сразу).</summary>
    public Dictionary<string, int>? MultiRequirements { get; init; }

    public override string ToString()
    {
        if (MultiRequirements != null)
        {
            var parts = string.Join(", ", MultiRequirements.Select(kv => $"{kv.Value}x {kv.Key}"));
            return $"[Ритуальное] {parts} → {Fmt.Money(Reward)} монет + постоянный бонус к цене растений Жары";
        }
        string extra = ExtraItemName != null ? $" + 1x {ExtraItemName}" : "";
        return $"{Quantity}x {PlantName}{extra} → {Fmt.Money(Reward)} монет" + (IsRitual ? " [Ритуальное]" : "");
    }
}
