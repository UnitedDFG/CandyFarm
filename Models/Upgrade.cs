using CommunityToolkit.Mvvm.ComponentModel;

namespace CandyFarm.Models;

// Улучшение, которое можно купить один раз
public class Upgrade : ObservableObject
{
    private bool _isBought;

    public string Name { get; }
    public int Price { get; }
    public UpgradeKind Kind { get; }

    public bool IsBought
    {
        get { return _isBought; }
        set
        {
            SetProperty(ref _isBought, value);
            OnPropertyChanged(nameof(ButtonText));
            OnPropertyChanged(nameof(CanBuy));
        }
    }

    public bool CanBuy
    {
        get { return !_isBought; }
    }

    public string ButtonText
    {
        get { return _isBought ? "Куплено" : "Купить за " + Price; }
    }

    public Upgrade(string name, int price, UpgradeKind kind)
    {
        Name = name;
        Price = price;
        Kind = kind;
    }
}
