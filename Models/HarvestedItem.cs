namespace CandyFarm.Models;

public class HarvestedItem
{
    public required string PlantName { get; init; }
    public required decimal Price { get; init; } // 0 для гнили
    public bool IsRot { get; init; }
    public bool IsAlchemyItem { get; init; } // напр. "Гнилой ирисочный томат"

    public string DisplayName => IsRot ? "Гниль" : PlantName;

    /// <summary>Подходит ли этот предмет склада как ингредиент алхимического рецепта с данным именем.
    /// "Гниль" — обобщённый ингредиент: подходит любая сгнившая продукция, независимо от исходного растения.
    /// Любое другое имя — точное совпадение с конкретным (не сгнившим) товаром, включая алхимические предметы
    /// вроде "Гнилой ирисочный томат", которые хранятся как обычный, не помеченный гнилью предмет.</summary>
    public bool MatchesIngredient(string ingredientName) =>
        ingredientName == "Гниль" ? IsRot : (!IsRot && PlantName == ingredientName);
}
