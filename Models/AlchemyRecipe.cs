namespace CandyFarm.Models;

public class AlchemyRecipe
{
    public required string Name { get; init; }
    public required string Description { get; init; }
    /// <summary>Требуемые ингредиенты: имя предмета склада -> количество.</summary>
    public required Dictionary<string, int> Ingredients { get; init; }
    /// <summary>Номер сборника рецептов (1 — открывается вместе с лавкой).</summary>
    public int Book { get; init; } = 1;
}
