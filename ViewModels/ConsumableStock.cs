namespace CandyFarm.ViewModels;

public class ConsumableStock : ViewModelBase
{
    public required string Name { get; init; }

    private int _count;
    public int Count
    {
        get => _count;
        set => Set(ref _count, value);
    }
}
