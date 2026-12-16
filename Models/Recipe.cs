namespace CandyFarm.Models;

public class RecipeIngredient
{
    public string PlantName { get; set; } = "";
    public int Count { get; set; }
}

// Рецепт алхимии: из урожая на складе делаем новый товар
public class Recipe
{
    public string Name { get; set; } = "";
    public int Price { get; set; }
    public List<RecipeIngredient> Ingredients { get; set; } = new List<RecipeIngredient>();

    public string Text
    {
        get
        {
            string text = Name + " (цена " + Price + "): ";
            foreach (RecipeIngredient ingredient in Ingredients)
            {
                text += ingredient.Count + " x " + ingredient.PlantName + "; ";
            }
            return text;
        }
    }
}
