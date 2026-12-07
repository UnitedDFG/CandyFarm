using CommunityToolkit.Mvvm.ComponentModel;

namespace CandyFarm.Models;

public class Bed : ObservableObject
{
    private string? _plantName;

    public int Number { get; }

    public string? PlantName
    {
        get => _plantName;
        set => SetProperty(ref _plantName, value);
    }

    public Bed(int number)
    {
        Number = number;
    }
}
