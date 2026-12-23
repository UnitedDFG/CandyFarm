using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using CandyFarm.Models;

namespace CandyFarm.ViewModels;

// Доска закупок: обычные объявления и ритуальное объявление Солнцестояния
public class MarketViewModel : ViewModelBase
{
    private readonly MainViewModel _game;

    public ObservableCollection<MarketOrder> RegularOrders { get; } = new();

    public ICommand FulfillCommand { get; }

    public MarketViewModel(MainViewModel game)
    {
        _game = game;
        FulfillCommand = new RelayCommand(o => _game.FulfillOrder((MarketOrder)o!));
        _game.Orders.CollectionChanged += (_, _) => Refresh();
        Refresh();
    }

    public string Header => $"Доска закупок ({_game.Orders.Count})";

    public MarketOrder? RitualOrder => _game.Orders.FirstOrDefault(o => o.IsRitual);
    public bool HasRitual => RitualOrder != null;
    public bool NoRitual => RitualOrder == null;
    public string RitualText => RitualOrder?.ToString() ?? "";

    private void Refresh()
    {
        RegularOrders.Clear();
        foreach (var o in _game.Orders.Where(o => !o.IsRitual)) RegularOrders.Add(o);

        Raise(nameof(Header));
        Raise(nameof(RitualOrder));
        Raise(nameof(HasRitual));
        Raise(nameof(NoRitual));
        Raise(nameof(RitualText));
    }
}
