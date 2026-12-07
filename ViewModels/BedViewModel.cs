using CandyFarm.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CandyFarm.ViewModels;

public class BedViewModel : ObservableObject
{
    private readonly Bed _bed;

    public BedViewModel(Bed bed)
    {
        _bed = bed;
    }

    public string Title => $"Грядка {_bed.Number}";

    public string PlantText => _bed.PlantName ?? "Пусто";
}
