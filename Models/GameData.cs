namespace CandyFarm.Models;

public static class GameData
{
    // Пока только растения сезона Цветение, остальные добавим позже
    public static List<PlantDefinition> Plants = new()
    {
        new PlantDefinition { Name = "Карамельная вишня", GrowthDays = 2, SpoilDays = 2, BasePrice = 1, SeedPrice = 2, PincodeDigits = 3 },
        new PlantDefinition { Name = "Вафельный редис", GrowthDays = 3, SpoilDays = 1, BasePrice = 2, SeedPrice = 5, PincodeDigits = 3 },
        new PlantDefinition { Name = "Попкорновый початок", GrowthDays = 5, SpoilDays = 4, BasePrice = 4, SeedPrice = 9, PincodeDigits = 4 },
        new PlantDefinition { Name = "Сахарный одуванчик", GrowthDays = 1, SpoilDays = 1, BasePrice = 2, SeedPrice = 3, PincodeDigits = 4 },
        new PlantDefinition { Name = "Панакапуста", GrowthDays = 8, SpoilDays = 3, BasePrice = 8, SeedPrice = 12, PincodeDigits = 5 },
    };

    // Сорняки сезона Цветение
    public static List<WeedDefinition> Weeds = new()
    {
        new WeedDefinition { Name = "Вьюн", ChancePercent = 5, ClearDays = 2, SelfSpoilPenalty = 2, BlocksHarvest = true },
        new WeedDefinition { Name = "Пыльник", ChancePercent = 5, ClearDays = 2, AllSpoilPenalty = 1, BlocksHarvest = true },
    };

    public static Dictionary<PlantClass, string> ClassNames = new()
    {
        { PlantClass.Fruit, "Фруктовое" },
        { PlantClass.Flower, "Цветок" },
        { PlantClass.Vegetable, "Овощное" },
        { PlantClass.Cereal, "Злак" },
    };
}
