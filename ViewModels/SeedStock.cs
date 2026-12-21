using CandyFarm.Models;

namespace CandyFarm.ViewModels;

public class SeedStock : ViewModelBase
{
    public PlantDefinition Definition { get; }

    private int _count;
    public int Count
    {
        get => _count;
        set => Set(ref _count, value);
    }

    public SeedStock(PlantDefinition def, int count)
    {
        Definition = def;
        _count = count;
    }
}
