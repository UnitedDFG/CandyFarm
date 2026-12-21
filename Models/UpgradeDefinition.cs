namespace CandyFarm.Models;

public enum UpgradeEffect
{
    AddBed,
    PriceChanceBonus,      // шанс получить +N к цене при сборе (эффекты складываются, каждый бросается отдельно)
    FlatPriceBonus,        // гарантированное +N к цене всех растений
    UnlockAlchemyShop,
    ChangePincode,         // изменение длины пинкода (Delta), с условием (Compare/Threshold); IntParam — доп. +к цене всех
    AddMarketOrderSlot,
    AddStorageSlots,
    UnlockFestivalShop,
    UnlockPond,
    UnlockAlchemyBook,     // IntParam = номер сборника (2 или 3)
    UnlockAdvancedSeeds
}

public class UpgradeDefinition
{
    public required string Description { get; init; }
    public required decimal Cost { get; init; }
    public required UpgradeEffect Effect { get; init; }
    public int IntParam { get; init; }       // напр. количество слотов / размер бонуса к цене
    public double DoubleParam { get; init; } // напр. шанс (0..1)

    public int Delta { get; init; }                                  // для ChangePincode
    public int Threshold { get; init; }                              // для ChangePincode
    public PincodeCompare Compare { get; init; } = PincodeCompare.Always; // для ChangePincode
}
