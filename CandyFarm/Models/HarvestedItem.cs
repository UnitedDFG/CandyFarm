namespace CandyFarm.Models;

public class HarvestedItem
{
    public required string PlantName { get; init; }
    public required decimal Price { get; init; } // 0 для гнили
    public bool IsRot { get; init; }
    public bool IsAlchemyItem { get; init; } // напр. "Гнилой ирисочный томат"

    public string DisplayName => IsRot ? "Гниль" : PlantName;

    public bool MatchesIngredient(string ingredientName) =>
        ingredientName == "Гниль" ? IsRot : (!IsRot && PlantName == ingredientName);
}
