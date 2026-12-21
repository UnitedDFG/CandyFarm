using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using CandyFarm.Models;

namespace CandyFarm.ViewModels;

// Магазин: семена, открытие растений, улучшения и фестивальная грядка
public class ShopViewModel : ViewModelBase
{
    private readonly MainViewModel _game;

    public ObservableCollection<PlantDefinition> BuyablePlants { get; } = new();
    public ObservableCollection<PlantDefinition> LockedPlants { get; } = new();

    public ICommand BuySeedsCommand { get; }
    public ICommand UnlockPlantCommand { get; }
    public ICommand BuyUpgradeCommand { get; }
    public ICommand BuyFestivalBedCommand { get; }

    public ShopViewModel(MainViewModel game)
    {
        _game = game;

        BuySeedsCommand = new RelayCommand(p => _game.BuySeeds((PlantDefinition)p!));
        UnlockPlantCommand = new RelayCommand(p => _game.UnlockPlant((PlantDefinition)p!));
        BuyUpgradeCommand = new RelayCommand(_ => _game.BuyNextUpgrade(), _ => CanBuyUpgrade);
        BuyFestivalBedCommand = new RelayCommand(_ => _game.BuyFestivalBed(), _ => CanBuyFestivalBed);

        _game.PropertyChanged += Game_PropertyChanged;
        _game.UnlockedPlantDefs.CollectionChanged += (_, _) => Refresh();
        _game.FestivalBedsChanged += Refresh;
        Refresh();
    }

    private void Game_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.Currency) or nameof(MainViewModel.NextUpgrade)
            or nameof(MainViewModel.ActiveFestival) or nameof(MainViewModel.FestivalShopUnlocked)
            or nameof(MainViewModel.AdvancedSeedsUnlocked))
            Refresh();
    }

    // ---------- Улучшения ----------
    public bool HasNextUpgrade => _game.NextUpgrade != null;
    public bool NoMoreUpgrades => _game.NextUpgrade == null;
    public string UpgradeDescription => _game.NextUpgrade?.Description ?? "";
    public string UpgradeCostText => _game.NextUpgrade == null ? "" : $"Цена: {Fmt.Money(_game.NextUpgrade.Cost)} монет";
    public bool CanBuyUpgrade => _game.NextUpgrade != null && _game.Currency >= _game.NextUpgrade.Cost;

    // ---------- Фестивальная грядка ----------
    private bool FestivalBedOffered =>
        _game.FestivalShopUnlocked && _game.ActiveFestival != FestivalType.None
        && !_game.IsFestivalBedPurchased(_game.ActiveFestival);

    public bool ShowFestivalBed => FestivalBedOffered;

    public bool CanBuyFestivalBed =>
        FestivalBedOffered && _game.Currency >= MainViewModel.FestivalBedCost[_game.ActiveFestival];

    public string FestivalBedDescription => !FestivalBedOffered ? "" :
        $"Грядка «{_game.ActiveFestivalName}» — растения этого фестиваля растут на ней в любой сезон. " +
        $"Цена: {Fmt.Money(MainViewModel.FestivalBedCost[_game.ActiveFestival])}";

    // Название сезона фестиваля — по нему XAML красит карточку
    public string FestivalSeasonKey => _game.ActiveFestival switch
    {
        FestivalType.Balloons => "Blossom",
        FestivalType.Solstice => "Heat",
        FestivalType.FoodBattle => "Decay",
        FestivalType.YearBirth => "Frost",
        _ => ""
    };

    private void Refresh()
    {
        // Семена фестиваля продаются напрямую, пока фестиваль активен
        var buyable = _game.UnlockedPlantDefs.ToList();
        if (_game.FestivalShopUnlocked && _game.ActiveFestival != FestivalType.None)
            buyable.AddRange(GameData.FestivalPlants.Where(p => p.FestivalSource == _game.ActiveFestival));
        Fill(BuyablePlants, buyable);

        var locked = GameData.BasePlants.Where(p => !_game.UnlockedPlantDefs.Contains(p)
                                                     && (!p.RequiresAdvancedSeeds || _game.AdvancedSeedsUnlocked)).ToList();
        Fill(LockedPlants, locked);

        Raise(nameof(HasNextUpgrade));
        Raise(nameof(NoMoreUpgrades));
        Raise(nameof(UpgradeDescription));
        Raise(nameof(UpgradeCostText));
        Raise(nameof(CanBuyUpgrade));
        Raise(nameof(ShowFestivalBed));
        Raise(nameof(CanBuyFestivalBed));
        Raise(nameof(FestivalBedDescription));
        Raise(nameof(FestivalSeasonKey));
        CommandManager.InvalidateRequerySuggested();
    }

    private static void Fill(ObservableCollection<PlantDefinition> target, System.Collections.Generic.List<PlantDefinition> items)
    {
        if (target.SequenceEqual(items)) return;
        target.Clear();
        foreach (var item in items) target.Add(item);
    }
}
