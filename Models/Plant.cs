namespace CandyFarm.Models;

// Растение, которое сейчас растёт на грядке
public class Plant
{
    private bool _wasRipe;

    public PlantDefinition Definition { get; }
    public int DaysGrown { get; set; }
    public int DaysSpoiling { get; set; }

    // Сроки с учётом сезона на момент посадки
    public int SeasonGrowthDays { get; }
    public int SeasonSpoilDays { get; }

    // Эти три числа выставляет MainViewModel (соседи и сорняки)
    public int NeighborGrowthReduction { get; set; }
    public int NeighborSpoilBonus { get; set; }
    public int SpoilPenalty { get; set; }

    public Plant(PlantDefinition definition, bool inSeason)
    {
        Definition = definition;

        // вне своего сезона растение растёт в 2 раза дольше и портится в 2 раза быстрее
        if (inSeason)
        {
            SeasonGrowthDays = definition.GrowthDays;
            SeasonSpoilDays = definition.SpoilDays;
        }
        else
        {
            SeasonGrowthDays = definition.GrowthDays * 2;
            SeasonSpoilDays = Math.Max(1, definition.SpoilDays / 2);
        }
    }

    public int TotalGrowthDays
    {
        get { return Math.Max(1, SeasonGrowthDays - NeighborGrowthReduction); }
    }

    public int TotalSpoilDays
    {
        get { return Math.Max(1, SeasonSpoilDays + NeighborSpoilBonus - SpoilPenalty); }
    }

    // Если растение уже выросло, оно остаётся выросшим, даже когда пропал бонус от соседа
    public bool IsRipe
    {
        get
        {
            if (DaysGrown >= TotalGrowthDays)
            {
                _wasRipe = true;
            }
            return _wasRipe;
        }
    }

    // Портиться растение начинает только после того, как выросло
    public bool IsSpoiled
    {
        get { return IsRipe && DaysSpoiling >= TotalSpoilDays; }
    }

    public void NextDay()
    {
        if (!IsRipe)
        {
            DaysGrown++;
        }
        else
        {
            DaysSpoiling++;
        }
    }
}
