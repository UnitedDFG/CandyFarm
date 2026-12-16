using CandyFarm.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CandyFarm.ViewModels;

public class BedViewModel : ObservableObject
{
    private readonly MainViewModel _game;
    private readonly Random _random = new Random();

    private Plant? _plant;
    private Weed? _weed;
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
    public RelayCommand ClearWeedCommand { get; }

    public BedViewModel(MainViewModel game, int number)
    {
        _game = game;
        Number = number;

        PlantCommand = new RelayCommand(StartPlanting);
        ConfirmCodeCommand = new RelayCommand(ConfirmCode);
        CancelCommand = new RelayCommand(Cancel);
        HarvestCommand = new RelayCommand(Harvest);
        ClearWeedCommand = new RelayCommand(ClearWeed);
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

    public Weed? Weed
    {
        get { return _weed; }
        set
        {
            _weed = value;
            Refresh();
        }
    }

    public bool HasWeed
    {
        get { return _weed != null; }
    }

    public string WeedText
    {
        get
        {
            if (_weed == null) return "";
            return _weed.Definition.Name + ": прополото " + _weed.DaysCleared + "/" + _weed.Definition.ClearDays;
        }
    }

    // Некоторые сорняки не дают собрать урожай, пока их не прополоть
    public bool CanHarvest
    {
        get
        {
            if (_plant == null || !_plant.IsRipe) return false;
            if (_weed != null && _weed.Definition.BlocksHarvest) return false;
            return true;
        }
    }

    public string ClassText
    {
        get
        {
            if (_plant == null) return "";

            string text = GameData.ClassNames[_plant.Definition.Class];
            if (_plant.NeighborGrowthReduction > 0) text += ", рост -" + _plant.NeighborGrowthReduction + " (соседи)";
            if (_plant.NeighborSpoilBonus > 0) text += ", порча +" + _plant.NeighborSpoilBonus + " (цветы)";
            return text;
        }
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
        int digits = SelectedPlant.PincodeDigits - _game.CodeReduction;
        if (digits < 1) digits = 1;

        for (int i = 0; i < digits; i++)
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

        // злаки: есть шанс не потратить семя
        bool seedSaved = SelectedPlant.Class == PlantClass.Cereal && _game.Random.Next(100) < SelectedPlant.ClassValue;
        if (!seedSaved)
        {
            _game.UseSeed(SelectedPlant);
        }

        _plant = new Plant(SelectedPlant, _game.CurrentSeason == SelectedPlant.Season);
        IsEnteringCode = false;
        Message = seedSaved ? "Повезло — семя не потратилось!" : "";
        _game.RecalculateEffects();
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

        // овощные: есть шанс получить ещё одно такое же растение
        if (!_plant.IsSpoiled && _plant.Definition.Class == PlantClass.Vegetable
            && _game.Random.Next(100) < _plant.Definition.ClassValue)
        {
            HarvestedItem bonus = new HarvestedItem { PlantName = item.PlantName, Price = item.Price };
            _game.AddToStorage(bonus);
            Message = "Повезло — получено ещё одно растение!";
        }

        _plant = null;
        _game.RecalculateEffects();
        Refresh();
    }

    // Прополка вручную: засчитывается один раз в день
    private void ClearWeed()
    {
        if (_weed == null) return;

        if (_weed.LastClearDay == _game.Day)
        {
            Message = "Сегодня уже пололи, приходите завтра";
            return;
        }

        _weed.LastClearDay = _game.Day;
        _weed.DaysCleared++;

        if (_weed.DaysCleared >= _weed.Definition.ClearDays)
        {
            _weed = null;
            Message = "Сорняк убран";
            _game.RecalculateEffects();
        }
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

    public void Refresh()
    {
        OnPropertyChanged(nameof(HasWeed));
        OnPropertyChanged(nameof(WeedText));
        OnPropertyChanged(nameof(ClassText));
        OnPropertyChanged(nameof(Plant));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(CanChoosePlant));
        OnPropertyChanged(nameof(CanHarvest));
        OnPropertyChanged(nameof(PlantName));
        OnPropertyChanged(nameof(StatusText));
    }
}
