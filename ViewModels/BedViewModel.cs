using CandyFarm.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CandyFarm.ViewModels;

public class BedViewModel : ObservableObject
{
    private readonly MainViewModel _game;
    private readonly Random _random = new Random();

    private Plant? _plant;
    private PlantDefinition? _selectedPlant;
    private bool _isEnteringCode;
    private string _generatedCode = "";
    private string _enteredCode = "";
    private string _message = "";

    public int Number { get; }

    public List<PlantDefinition> Plants { get; } = GameData.Plants;

    public RelayCommand PlantCommand { get; }
    public RelayCommand ConfirmCodeCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand HarvestCommand { get; }

    public BedViewModel(MainViewModel game, int number)
    {
        _game = game;
        Number = number;

        PlantCommand = new RelayCommand(StartPlanting);
        ConfirmCodeCommand = new RelayCommand(ConfirmCode);
        CancelCommand = new RelayCommand(Cancel);
        HarvestCommand = new RelayCommand(Harvest);
    }

    public string Title
    {
        get { return "Грядка " + Number; }
    }

    public Plant? Plant
    {
        get { return _plant; }
    }

    public bool IsEmpty
    {
        get { return _plant == null; }
    }

    public bool CanChoosePlant
    {
        get { return _plant == null && !_isEnteringCode; }
    }

    public bool CanHarvest
    {
        get { return _plant != null && _plant.IsRipe; }
    }

    public string PlantName
    {
        get { return _plant == null ? "" : _plant.Definition.Name; }
    }

    public string StatusText
    {
        get
        {
            if (_plant == null) return "Пусто";
            if (_plant.IsSpoiled) return "Сгнило!";
            if (_plant.IsRipe) return "Созрело (порча " + _plant.DaysSpoiling + "/" + _plant.Definition.SpoilDays + ")";
            return "Растёт " + _plant.DaysGrown + "/" + _plant.Definition.GrowthDays;
        }
    }

    public PlantDefinition? SelectedPlant
    {
        get { return _selectedPlant; }
        set { SetProperty(ref _selectedPlant, value); }
    }

    public bool IsEnteringCode
    {
        get { return _isEnteringCode; }
        set
        {
            SetProperty(ref _isEnteringCode, value);
            OnPropertyChanged(nameof(CanChoosePlant));
        }
    }

    public string GeneratedCode
    {
        get { return _generatedCode; }
        set { SetProperty(ref _generatedCode, value); }
    }

    public string EnteredCode
    {
        get { return _enteredCode; }
        set { SetProperty(ref _enteredCode, value); }
    }

    public string Message
    {
        get { return _message; }
        set { SetProperty(ref _message, value); }
    }

    private void StartPlanting()
    {
        if (_plant != null)
        {
            return;
        }

        if (SelectedPlant == null)
        {
            Message = "Сначала выберите растение";
            return;
        }

        if (_game.GetSeedCount(SelectedPlant) <= 0)
        {
            Message = "Нет семян, купите их в магазине";
            return;
        }

        // пинкод - случайные цифры, игрок должен ввести такие же
        GeneratedCode = "";
        for (int i = 0; i < SelectedPlant.PincodeDigits; i++)
        {
            GeneratedCode += _random.Next(0, 10);
        }

        EnteredCode = "";
        Message = "";
        IsEnteringCode = true;
    }

    private void ConfirmCode()
    {
        if (SelectedPlant == null)
        {
            return;
        }

        if (EnteredCode != GeneratedCode)
        {
            Message = "Пинкод неверный, попробуйте снова";
            return;
        }

        _game.UseSeed(SelectedPlant);
        _plant = new Plant(SelectedPlant);
        IsEnteringCode = false;
        Message = "";
        Refresh();
    }

    private void Cancel()
    {
        IsEnteringCode = false;
        Message = "";
    }

    private void Harvest()
    {
        if (_plant == null || !_plant.IsRipe)
        {
            return;
        }

        HarvestedItem item = new HarvestedItem();
        item.PlantName = _plant.Definition.Name;

        if (_plant.IsSpoiled)
        {
            item.IsRot = true;
            item.Price = 0;
        }
        else
        {
            item.Price = _plant.Definition.BasePrice;
        }

        // урожай идёт на склад, продать его можно на панели "Склад"
        _game.AddToStorage(item);

        _plant = null;
        Refresh();
    }

    // вызывается из MainViewModel, когда наступает новый день
    public void NextDay()
    {
        if (_plant != null)
        {
            _plant.NextDay();
        }
        Refresh();
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(Plant));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(CanChoosePlant));
        OnPropertyChanged(nameof(CanHarvest));
        OnPropertyChanged(nameof(PlantName));
        OnPropertyChanged(nameof(StatusText));
    }
}
