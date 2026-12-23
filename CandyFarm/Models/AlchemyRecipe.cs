namespace CandyFarm.Models;

public class AlchemyRecipe
{
    public required string Name { get; init; }
    public required string Description { get; init; }
    /// Требуемые ингредиенты: имя предмета склада -> количество.
    public required Dictionary<string, int> Ingredients { get; init; }
    /// Номер сборника рецептов (1 — открывается вместе с лавкой).
    public int Book { get; init; } = 1;
}
