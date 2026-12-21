namespace CandyFarm.Models;

public class GameSaveData
{
    public decimal Currency { get; set; }
    public int TotalDay { get; set; } = 1;
    public int DayInSeason { get; set; } = 1;
    public Season CurrentSeason { get; set; }
    public int Year { get; set; }
    public bool AlchemyUnlocked { get; set; }
    public int AlchemyBookLevel { get; set; }
    public bool FestivalShopUnlocked { get; set; }
    public bool PondUnlocked { get; set; }
    public int PondUsedDay { get; set; }
    public bool AdvancedSeedsUnlocked { get; set; }
    public FestivalType ActiveFestival { get; set; }
    public int NextUpgradeIndex { get; set; }
    public int StorageCapacity { get; set; } = 5;
    public int MaxOrders { get; set; } = 1;

    public decimal FlatPriceBonus { get; set; }
    public List<ChanceBonusSaveData> ChanceBonuses { get; set; } = new();
    public List<PincodeRuleSaveData> PincodeRules { get; set; } = new();
    public decimal HeatPermanentBonus { get; set; }

    public int WeedChanceReduction { get; set; }
    public bool BigDisinfectionUsed { get; set; }
    public int NoWeedsDaysLeft { get; set; }
    public bool FestivalPotionActive { get; set; }
    public bool VictoryShown { get; set; }

    public bool FestivalsAllowed { get; set; }
    public bool RitualOrderIssuedThisFestival { get; set; }
    public List<FestivalType> PurchasedFestivalBedTypes { get; set; } = new();
    public double TotalPlaySeconds { get; set; }

    // Поля старого формата сохранений (читаются для совместимости)
    public int GlobalPincodeAdjust { get; set; }
    public double PriceBonusChance { get; set; }
    public int PriceBonusAmount { get; set; }

    public List<BedSaveData> Beds { get; set; } = new();
    public List<HarvestedSaveData> Storage { get; set; } = new();
    public List<OrderSaveData> Orders { get; set; } = new();
    public List<SeedSaveData> SeedStocks { get; set; } = new();
    public List<string> UnlockedPlantNames { get; set; } = new();
    public List<ConsumableSaveData> Consumables { get; set; } = new();
}

public class ChanceBonusSaveData
{
    public double Chance { get; set; }
    public int Amount { get; set; }
}

public class PincodeRuleSaveData
{
    public PincodeCompare Compare { get; set; }
    public int Threshold { get; set; }
    public int Delta { get; set; }
}

public class BedSaveData
{
    public int Index { get; set; }
    public FestivalType SpecialSeasonBed { get; set; }
    public Dictionary<string, int> PoisonDays { get; set; } = new();
    public string? PendingMessage { get; set; }
    public int PoisonProtectionDaysLeft { get; set; } // старый формат: одна общая отрава
    public PlantSaveData? Plant { get; set; }
    public WeedSaveData? Weed { get; set; }
}

public class PlantSaveData
{
    public string DefinitionName { get; set; } = "";
    public int DaysGrown { get; set; }
    public int DaysSpoiling { get; set; }
    public int HarvestsDone { get; set; }
    public int EffectiveGrowthDays { get; set; }
    public int EffectiveSpoilDays { get; set; }
    public int LastFertilizedDay { get; set; }
    public bool HasMatured { get; set; }
}

public class WeedSaveData
{
    public string DefinitionName { get; set; } = "";
    public int HandDaysDone { get; set; }
    public int LastHandClearDay { get; set; }
}

public class HarvestedSaveData
{
    public string PlantName { get; set; } = "";
    public decimal Price { get; set; }
    public bool IsRot { get; set; }
    public bool IsAlchemyItem { get; set; }
}

public class OrderSaveData
{
    public string PlantName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Reward { get; set; }
    public bool IsRitual { get; set; }
    public bool IsFoodBattleBonus { get; set; }
    public string? ExtraItemName { get; set; }
    public bool RequiresWaffleSet { get; set; } // старый формат
    public int DayCreated { get; set; }
    public Dictionary<string, int>? MultiRequirements { get; set; }
}

public class SeedSaveData
{
    public string DefinitionName { get; set; } = "";
    public int Count { get; set; }
}

public class ConsumableSaveData
{
    public string Name { get; set; } = "";
    public int Count { get; set; }
}
