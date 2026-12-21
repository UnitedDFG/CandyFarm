using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CandyFarm.Models;

public class PlantInstance : INotifyPropertyChanged
{
    public PlantDefinition Definition { get; }

    private int _daysGrown;
    public int DaysGrown
    {
        get => _daysGrown;
        set { _daysGrown = value; NotifyProgress(); }
    }

    private int _daysSpoiling;
    public int DaysSpoiling
    {
        get => _daysSpoiling;
        set { _daysSpoiling = value; NotifyProgress(); }
    }

    public int HarvestsDone { get; set; }

    /// <summary>Игровой день (TotalDay), в который растение в последний раз удобряли — не даёт удобрить дважды за день.</summary>
    public int LastFertilizedDay { get; set; }

    /// <summary>Срок роста с учётом сезона, сорняков, удобрений и полива (без влияния соседей).
    /// Перед любым изменением фиксируем, что растение уже выросло — оно не должно "разрастаться" заново.</summary>
    private int _effectiveGrowthDays;
    public int EffectiveGrowthDays
    {
        get => _effectiveGrowthDays;
        set { LatchMaturity(); _effectiveGrowthDays = value; }
    }

    public int EffectiveSpoilDays { get; set; }

    /// <summary>Растение уже достигло зрелости. Раз выросшее, оно остаётся выросшим, даже если бонус
    /// от соседа пропал (собрали соседний фрукт) или сорняк продлил рост.</summary>
    private bool _hasMatured;
    public bool HasMatured
    {
        get => _hasMatured;
        set => _hasMatured = value;
    }

    private void LatchMaturity()
    {
        if (DaysGrown >= TotalGrowthDays) _hasMatured = true;
    }

    /// <summary>Сбрасывает зрелость — нужно деревьям, которые после сбора снова "отрастают".</summary>
    public void ResetMaturity() => _hasMatured = false;

    /// <summary>Бонусы от соседних грядок (классы растений). Пересчитываются в MainViewModel.</summary>
    public int NeighborGrowthReduction { get; private set; }
    public int NeighborSpoilBonus { get; private set; }

    public int TotalGrowthDays => Math.Max(1, EffectiveGrowthDays - NeighborGrowthReduction);
    public int TotalSpoilDays => Math.Max(1, EffectiveSpoilDays + NeighborSpoilBonus);

    public bool IsMature => _hasMatured || DaysGrown >= TotalGrowthDays;
    public bool IsSpoiled => IsMature && DaysSpoiling >= TotalSpoilDays;

    public string ProgressText => IsMature
        ? (IsSpoiled ? "Сгнило!" : $"Созрело (порча {DaysSpoiling}/{TotalSpoilDays})")
        : $"Растёт {DaysGrown}/{TotalGrowthDays}";

    public PlantInstance(PlantDefinition def, int effectiveGrowthDays, int effectiveSpoilDays)
    {
        Definition = def;
        EffectiveGrowthDays = effectiveGrowthDays;
        EffectiveSpoilDays = effectiveSpoilDays;
    }

    public void SetNeighborEffects(int growthReduction, int spoilBonus)
    {
        if (growthReduction == NeighborGrowthReduction && spoilBonus == NeighborSpoilBonus) return;
        LatchMaturity(); // если растение уже выросло (в т.ч. благодаря соседу), зрелость не пропадает
        NeighborGrowthReduction = growthReduction;
        NeighborSpoilBonus = spoilBonus;
        NotifyProgress();
    }

    private void NotifyProgress()
    {
        OnChanged(nameof(DaysGrown));
        OnChanged(nameof(IsMature));
        OnChanged(nameof(IsSpoiled));
        OnChanged(nameof(ProgressText));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
