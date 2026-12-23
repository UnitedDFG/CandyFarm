using System.Linq;
using CandyFarm.Models;

namespace CandyFarm.ViewModels;

public class IngredientDisplay
{
    public required string Name { get; init; }
    public required int Required { get; init; }
    public required int Have { get; init; }
    public bool HasEnough => Have >= Required;
    public string Text => $"{Name}: {Have}/{Required}";
}

public class RecipeDisplay
{
    public required AlchemyRecipe Recipe { get; init; }
    public string Name => Recipe.Name;
    public string Description => Recipe.Book > 1 ? $"[Сборник {Recipe.Book}] {Recipe.Description}" : Recipe.Description;
    public required List<IngredientDisplay> Ingredients { get; init; }

    public string? BlockReason { get; init; }

    public bool CanCraft => string.IsNullOrEmpty(BlockReason) && Ingredients.All(i => i.HasEnough);
}
