namespace CandyFarm.Models;

// Сорняк, который сейчас растёт на грядке
public class Weed
{
    public WeedDefinition Definition { get; }
    public int DaysCleared { get; set; }
    public int LastClearDay { get; set; }

    public Weed(WeedDefinition definition)
    {
        Definition = definition;
    }
}
