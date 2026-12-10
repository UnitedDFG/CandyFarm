namespace CandyFarm.Models;

// Растение, которое сейчас растёт на грядке
public class Plant
{
    public PlantDefinition Definition { get; }
    public int DaysGrown { get; set; }
    public int DaysSpoiling { get; set; }

    public Plant(PlantDefinition definition)
    {
        Definition = definition;
    }

    public bool IsRipe
    {
        get { return DaysGrown >= Definition.GrowthDays; }
    }

    // Портиться растение начинает только после того, как выросло
    public bool IsSpoiled
    {
        get { return IsRipe && DaysSpoiling >= Definition.SpoilDays; }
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
