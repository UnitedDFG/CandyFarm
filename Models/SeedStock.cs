using CommunityToolkit.Mvvm.ComponentModel;

namespace CandyFarm.Models;

// Сколько семян одного растения есть у игрока
public class SeedStock : ObservableObject
{
    private int _count;
    private int _price;

    public PlantDefinition Plant { get; }

    public int Count
    {
        get { return _count; }
        set
        {
            SetProperty(ref _count, value);
            OnPropertyChanged(nameof(Text));
        }
    }

    // Текущая цена пачки семян (на фестивале дешевле)
    public int Price
    {
        get { return _price; }
        set { SetProperty(ref _price, value); }
    }

    public string Text
    {
        get { return Plant.Name + ": " + Count + " шт."; }
    }

    public SeedStock(PlantDefinition plant, int count)
    {
        Plant = plant;
        _count = count;
        _price = plant.SeedPrice;
    }
}
