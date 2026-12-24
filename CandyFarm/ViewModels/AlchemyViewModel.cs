using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using CandyFarm.Models;

namespace CandyFarm.ViewModels;

public class AlchemyViewModel : ViewModelBase
{
    private readonly MainViewModel _game;

    public ICommand CraftCommand { get; }

    public AlchemyViewModel(MainViewModel game)
    {
        _game = game;
        CraftCommand = new RelayCommand(r => _game.Craft(((RecipeDisplay)r!).Recipe));

        _game.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainViewModel.AlchemyUnlocked) or MainViewModel.PotionStateChanged) Refresh();
        };
        _game.Storage.CollectionChanged += (_, _) => Refresh();
        Refresh();
    }

    public bool IsVisible => _game.AlchemyUnlocked;

    private List<RecipeDisplay> _recipes = new();
    public List<RecipeDisplay> Recipes
    {
        get => _recipes;
        private set => Set(ref _recipes, value);
    }

    private void Refresh()
    {
        Raise(nameof(IsVisible));

        // Показываем рецепты только из открытых сборников
        Recipes = GameData.AlchemyRecipes.Where(r => r.Book <= _game.AlchemyBookLevel).Select(recipe => new RecipeDisplay
        {
            Recipe = recipe,
            BlockReason = _game.GetRecipeBlockReason(recipe),
            Ingredients = recipe.Ingredients.Select(kv => new IngredientDisplay
            {
                Name = kv.Key,
                Required = kv.Value,
                Have = _game.Storage.Count(i => i.MatchesIngredient(kv.Key))
            }).ToList()
        }).ToList();
    }
}
