using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using CandyFarm.Models;
using CandyFarm.Services;

namespace CandyFarm.ViewModels;

// ViewModel одной грядки: всё, что раньше делал код в BedControl.xaml.cs
public class BedViewModel : ViewModelBase, IDisposable
{
    private readonly MainViewModel _game;
    private readonly IDialogService _dialog;
    private readonly List<SeedStock> _watchedSeeds = new();
    private readonly List<ConsumableStock> _watchedConsumables = new();
    private PlantInstance? _watchedPlant;
    private WeedInstance? _watchedWeed;

    public BedSlot Slot { get; }

    public ObservableCollection<PlantSeedOption> PlantOptions { get; } = new();

    public ICommand PlantCommand { get; }
    public ICommand ConfirmPincodeCommand { get; }
    public ICommand CancelPincodeCommand { get; }
    public ICommand HarvestCommand { get; }
    public ICommand ClearWeedCommand { get; }
    public ICommand ApplyActionCommand { get; }
    public ICommand AcknowledgeCommand { get; }

    public BedViewModel(MainViewModel game, IDialogService dialog, BedSlot slot)
    {
        _game = game;
        _dialog = dialog;
        Slot = slot;

        PlantCommand = new RelayCommand(_ => StartPlanting());
        ConfirmPincodeCommand = new RelayCommand(_ => ConfirmPincode());
        CancelPincodeCommand = new RelayCommand(_ => IsPincodeOpen = false);
        HarvestCommand = new RelayCommand(_ => { _game.Harvest(Slot); Refresh(); });
        ClearWeedCommand = new RelayCommand(_ => { _game.ClearWeedByHand(Slot); Refresh(); });
        ApplyActionCommand = new RelayCommand(_ => ApplyAction());
        AcknowledgeCommand = new RelayCommand(_ => { _game.AcknowledgeMessage(Slot); Refresh(); });

        Slot.PropertyChanged += Slot_PropertyChanged;
        _game.PropertyChanged += Game_PropertyChanged;
        _game.SeedStocks.CollectionChanged += SeedStocks_Changed;
        _game.Consumables.CollectionChanged += Consumables_Changed;

        WatchSeedStocks();
        WatchConsumables();
        RefreshPlantOptions();
        Refresh();
    }

    public void Dispose()
    {
        Slot.PropertyChanged -= Slot_PropertyChanged;
        _game.PropertyChanged -= Game_PropertyChanged;
        _game.SeedStocks.CollectionChanged -= SeedStocks_Changed;
        _game.Consumables.CollectionChanged -= Consumables_Changed;
        foreach (var s in _watchedSeeds) s.PropertyChanged -= SeedStock_Changed;
        foreach (var c in _watchedConsumables) c.PropertyChanged -= Consumable_Changed;
        if (_watchedPlant != null) _watchedPlant.PropertyChanged -= Plant_Changed;
        if (_watchedWeed != null) _watchedWeed.PropertyChanged -= Weed_Changed;
    }

    // ---------- Заголовок и цвет ----------
    public string Title => $"Грядка {Slot.Index + 1}";

    private Season? FestivalSeason => Slot.SpecialSeasonBed switch
    {
        FestivalType.Balloons => Season.Blossom,
        FestivalType.Solstice => Season.Heat,
        FestivalType.FoodBattle => Season.Decay,
        FestivalType.YearBirth => Season.Frost,
        _ => null
    };

    // Строка с названием сезона для фестивальной грядки ("" для обычной): по ней XAML выбирает цвет
    public string FestivalSeasonKey => FestivalSeason?.ToString() ?? "";
    public bool IsFestivalBed => FestivalSeason != null;
    public string FestivalLabel => FestivalSeason == null ? "" : $"({GameData.SeasonNames[FestivalSeason.Value]})";

    // ---------- Сообщение "растение съедено" ----------
    public bool HasPendingMessage => Slot.PendingMessage != null;
    public string PendingMessage => Slot.PendingMessage ?? "";

    // ---------- Пустая / занятая грядка ----------
    public bool ShowEmptyPanel => Slot.Plant == null && !HasPendingMessage;
    public bool HasPlant => Slot.Plant != null;
    public string PlantName => Slot.Plant?.Definition.Name ?? "";
    public string ProgressText => Slot.Plant?.ProgressText ?? "";

    public string ClassText
    {
        get
        {
            var plant = Slot.Plant;
            if (plant == null) return "";
            var text = GameData.PlantClassNames[plant.Definition.Class];
            if (plant.NeighborGrowthReduction > 0) text += $" · рост −{plant.NeighborGrowthReduction} (соседи)";
            if (plant.NeighborSpoilBonus > 0) text += $" · порча +{plant.NeighborSpoilBonus} (цветы)";
            return text;
        }
    }

    public bool CanHarvest =>
        Slot.Plant != null && Slot.Plant.IsMature && Slot.Weed?.Definition.HasEffect(WeedEffectType.BlockHarvest) != true;

    // ---------- Выбор растения ----------
    private PlantSeedOption? _selectedPlant;
    public PlantSeedOption? SelectedPlant
    {
        get => _selectedPlant;
        set => Set(ref _selectedPlant, value);
    }

    // ---------- Сорняк и защита ----------
    public bool HasWeed => Slot.Weed != null;

    public string WeedText => Slot.Weed == null ? "" :
        $"{Slot.Weed.Definition.Name} — очищено {Slot.Weed.HandDaysDone}/{Slot.Weed.Definition.HandClearDays} дн.";

    public bool CanClearWeed => Slot.Weed != null && Slot.Weed.LastHandClearDay != _game.TotalDay;

    public string ClearWeedText => CanClearWeed
        ? "Чистить вручную (засчитается как 1 день)"
        : "Сегодня уже чистили — приходите завтра";

    public bool HasProtection => !string.IsNullOrEmpty(Slot.PoisonSummary);
    public string ProtectionText => HasProtection ? $"🛡 {Slot.PoisonSummary}" : "";

    // ---------- Действия на грядке: удобрения, отрава, полив ----------
    private List<BedActionOption> _actions = new();
    public List<BedActionOption> Actions
    {
        get => _actions;
        private set { _actions = value; Raise(); Raise(nameof(HasActions)); }
    }

    public bool HasActions => _actions.Count > 0 && !HasPendingMessage;

    private BedActionOption? _selectedAction;
    public BedActionOption? SelectedAction
    {
        get => _selectedAction;
        set => Set(ref _selectedAction, value);
    }

    // ---------- Пинкод ----------
    private bool _isPincodeOpen;
    public bool IsPincodeOpen { get => _isPincodeOpen; set => Set(ref _isPincodeOpen, value); }

    private string _generatedCode = "";
    public string GeneratedCode { get => _generatedCode; private set => Set(ref _generatedCode, value); }

    private string _enteredCode = "";
    public string EnteredCode
    {
        get => _enteredCode;
        set
        {
            // можно вводить только цифры
            var digits = new string((value ?? "").Where(char.IsDigit).ToArray());
            _enteredCode = digits;
            Raise();
        }
    }

    private string _pincodeError = "";
    public string PincodeError
    {
        get => _pincodeError;
        private set { if (Set(ref _pincodeError, value)) Raise(nameof(HasPincodeError)); }
    }
    public bool HasPincodeError => _pincodeError != "";

    private void StartPlanting()
    {
        if (SelectedPlant == null)
        {
            _dialog.ShowInfo("Посадка", "Сначала выберите растение из списка.");
            return;
        }

        var def = SelectedPlant.Definition;
        int digits = _game.EffectivePincodeDigits(def);
        if (digits == 0)
        {
            // Пинкод 0 — растение садится сразу
            _game.TryPlant(Slot, def, "", "");
            Refresh();
            return;
        }

        GeneratedCode = _game.GeneratePincode(digits);
        EnteredCode = "";
        PincodeError = "";
        IsPincodeOpen = true;
    }

    private void ConfirmPincode()
    {
        if (SelectedPlant == null) { IsPincodeOpen = false; return; }

        if (EnteredCode != GeneratedCode)
        {
            PincodeError = "Пинкод неверный, попробуйте снова.";
            return;
        }

        _game.TryPlant(Slot, SelectedPlant.Definition, GeneratedCode, EnteredCode);
        IsPincodeOpen = false;
        Refresh();
    }

    private void ApplyAction()
    {
        if (SelectedAction == null)
        {
            _dialog.ShowInfo("Действие", "Сначала выберите действие из списка.");
            return;
        }

        if (SelectedAction.IsPondWater) _game.WaterPlant(Slot);
        else _game.UseConsumable(Slot, SelectedAction.Name);
        Refresh();
    }

    // ---------- Обновление ----------
    private void Slot_PropertyChanged(object? sender, PropertyChangedEventArgs e) => Refresh();
    private void Plant_Changed(object? sender, PropertyChangedEventArgs e) => Refresh();
    private void Weed_Changed(object? sender, PropertyChangedEventArgs e) => Refresh();

    private void Game_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // новый день сбрасывает "один раз в день" для прополки и удобрения
        if (e.PropertyName is nameof(MainViewModel.TotalDay) or nameof(MainViewModel.PondAvailable)) Refresh();
    }

    public void Refresh()
    {
        if (_watchedPlant != Slot.Plant)
        {
            if (_watchedPlant != null) _watchedPlant.PropertyChanged -= Plant_Changed;
            _watchedPlant = Slot.Plant;
            if (_watchedPlant != null) _watchedPlant.PropertyChanged += Plant_Changed;
        }
        if (_watchedWeed != Slot.Weed)
        {
            if (_watchedWeed != null) _watchedWeed.PropertyChanged -= Weed_Changed;
            _watchedWeed = Slot.Weed;
            if (_watchedWeed != null) _watchedWeed.PropertyChanged += Weed_Changed;
        }

        Raise(nameof(Title));
        Raise(nameof(FestivalSeasonKey));
        Raise(nameof(IsFestivalBed));
        Raise(nameof(FestivalLabel));
        Raise(nameof(HasPendingMessage));
        Raise(nameof(PendingMessage));
        Raise(nameof(ShowEmptyPanel));
        Raise(nameof(HasPlant));
        Raise(nameof(PlantName));
        Raise(nameof(ProgressText));
        Raise(nameof(ClassText));
        Raise(nameof(CanHarvest));
        Raise(nameof(HasWeed));
        Raise(nameof(WeedText));
        Raise(nameof(CanClearWeed));
        Raise(nameof(ClearWeedText));
        Raise(nameof(HasProtection));
        Raise(nameof(ProtectionText));
        RefreshActions();
    }

    private void RefreshActions()
    {
        var options = _game.Consumables
            .Where(c => c.Count > 0 && IsConsumableEligible(c.Name))
            .Select(c => new BedActionOption { Name = c.Name, Display = $"{c.Name} (x{c.Count})" })
            .ToList();

        if (_game.PondAvailable && Slot.Plant != null && !Slot.Plant.IsMature)
            options.Add(new BedActionOption { Name = "__PondWater__", Display = "Полить из пруда (−1 день роста)", IsPondWater = true });

        var previous = SelectedAction?.Name;
        Actions = options;
        SelectedAction = options.FirstOrDefault(o => o.Name == previous) ?? options.FirstOrDefault();
        Raise(nameof(HasActions));
    }

    private bool IsConsumableEligible(string name)
    {
        if (name is "Удобрение" or "Хорошее удобрение")
        {
            if (Slot.Plant == null || Slot.Plant.IsMature) return false;      // только пока растение растёт
            if (Slot.Plant.LastFertilizedDay == _game.TotalDay) return false; // не чаще раза в день
        }
        return true;
    }

    // ---------- Синхронизация списка семян и зелий ----------
    private void SeedStocks_Changed(object? sender, NotifyCollectionChangedEventArgs e)
    {
        WatchSeedStocks();
        RefreshPlantOptions();
    }

    private void WatchSeedStocks()
    {
        foreach (var s in _watchedSeeds) s.PropertyChanged -= SeedStock_Changed;
        _watchedSeeds.Clear();
        foreach (var s in _game.SeedStocks)
        {
            s.PropertyChanged += SeedStock_Changed;
            _watchedSeeds.Add(s);
        }
    }

    private void SeedStock_Changed(object? sender, PropertyChangedEventArgs e) => RefreshPlantOptions();

    private void RefreshPlantOptions()
    {
        foreach (var stock in _game.SeedStocks)
        {
            var existing = PlantOptions.FirstOrDefault(o => ReferenceEquals(o.Definition, stock.Definition));
            if (stock.Count > 0)
            {
                if (existing == null) PlantOptions.Add(new PlantSeedOption(stock.Definition, stock.Count));
                else existing.Count = stock.Count;
            }
            else if (existing != null)
            {
                PlantOptions.Remove(existing);
            }
        }
    }

    private void Consumables_Changed(object? sender, NotifyCollectionChangedEventArgs e)
    {
        WatchConsumables();
        RefreshActions();
    }

    private void WatchConsumables()
    {
        foreach (var c in _watchedConsumables) c.PropertyChanged -= Consumable_Changed;
        _watchedConsumables.Clear();
        foreach (var c in _game.Consumables)
        {
            c.PropertyChanged += Consumable_Changed;
            _watchedConsumables.Add(c);
        }
    }

    private void Consumable_Changed(object? sender, PropertyChangedEventArgs e) => RefreshActions();
}
