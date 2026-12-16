namespace CandyFarm.Models;

public class PlantDefinition
{
    public string Name { get; set; } = "";
    public int GrowthDays { get; set; }
    public int SpoilDays { get; set; }
    public int BasePrice { get; set; }
    public int SeedPrice { get; set; }
    public int PincodeDigits { get; set; }
    // Сезон, в котором растение растёт нормально
    public Season Season { get; set; } = Season.Blossom;
    public PlantClass Class { get; set; }
    public int ClassValue { get; set; }
}
