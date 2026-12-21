using CandyFarm.Models;

namespace CandyFarm.ViewModels;

public class PlantSeedOption : ViewModelBase
{
    public PlantDefinition Definition { get; }

    private int _count;
    public int Count
    {
        get => _count;
        set
        {
            if (Set(ref _count, value)) Raise(nameof(Display));
        }
    }

    public string Display => $"{Definition.Name} (семян: {Count})";

    public PlantSeedOption(PlantDefinition definition, int count)
    {
        Definition = definition;
        _count = count;
    }

    public override bool Equals(object? obj) => obj is PlantSeedOption o && ReferenceEquals(o.Definition, Definition);
    public override int GetHashCode() => Definition.GetHashCode();
}
