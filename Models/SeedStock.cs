using CommunityToolkit.Mvvm.ComponentModel;

namespace CandyFarm.Models;

// Сколько семян одного растения есть у игрока
public class SeedStock : ObservableObject
{
    private int _count;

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

    public string Text
    {
        get { return Plant.Name + ": " + Count + " шт."; }
    }

    public SeedStock(PlantDefinition plant, int count)
    {
        Plant = plant;
        _count = count;
    }
}
