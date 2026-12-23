using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using System.Threading.Tasks;
using CandyFarm.Models;
using CandyFarm.Services;

namespace CandyFarm.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly Random _rng = new();
    private readonly IDialogService _dialog;
    private System.Timers.Timer? _clock;

    private DateTime _sessionStartUtc = DateTime.UtcNow;
    private TimeSpan _priorPlayTime = TimeSpan.Zero;
    public TimeSpan PlayTime => _priorPlayTime + (DateTime.UtcNow - _sessionStartUtc);

    public const string PotionStateChanged = "PotionState";

    private sealed record PincodeRule(PincodeCompare Compare, int Threshold, int Delta);
    private sealed record ChanceBonus(double Chance, int Amount);

    // ---------- Состояние мира ----------
    public ObservableCollection<BedSlot> Beds { get; } = new();
    public ObservableCollection<HarvestedItem> Storage { get; } = new();
    public ObservableCollection<MarketOrder> Orders { get; } = new();
    public ObservableCollection<SeedStock> SeedStocks { get; } = new();
    public ObservableCollection<PlantDefinition> UnlockedPlantDefs { get; } = new();
    public ObservableCollection<string> Log { get; } = new();
    public ObservableCollection<ConsumableStock> Consumables { get; } = new();

    private int _storageCapacity = 5;
    public int StorageCapacity { get => _storageCapacity; set { if (Set(ref _storageCapacity, value)) Raise(nameof(StorageTitle)); } }
    public string StorageTitle => $"Склад ({Storage.Count}/{StorageCapacity})";

    private int _maxOrders = 1;
    public int MaxOrders { get => _maxOrders; set => Set(ref _maxOrders, value); }

    private decimal _currency = 0;
    public decimal Currency
    {
        get => _currency;
        set { if (Set(ref _currency, value)) CheckVictory(); }
    }

    private int _totalDay = 1;
    public int TotalDay
    {
        get => _totalDay;
        set { if (Set(ref _totalDay, value)) Raise(nameof(PondAvailable)); }
    }

    private int _dayInSeason = 1;
    public int DayInSeason { get => _dayInSeason; set => Set(ref _dayInSeason, value); }

    private Season _currentSeason = Season.Blossom;
    public Season CurrentSeason { get => _currentSeason; set { Set(ref _currentSeason, value); Raise(nameof(CurrentSeasonName)); } }
    public string CurrentSeasonName => GameData.SeasonNames[CurrentSeason];

    private int _year = 0;
    public int Year { get => _year; set { if (Set(ref _year, value)) Raise(nameof(YearNumber)); } }
    public int YearNumber => Year + 1;
    public int DaysPerSeason => GameData.DaysPerSeason;
    public decimal WinGoal => GameData.WinGoal;

    private bool _alchemyUnlocked;
    public bool AlchemyUnlocked { get => _alchemyUnlocked; set => Set(ref _alchemyUnlocked, value); }

    private int _alchemyBookLevel;
    public int AlchemyBookLevel
    {
        get => _alchemyBookLevel;
        set { if (Set(ref _alchemyBookLevel, value)) Raise(PotionStateChanged); }
    }

    private bool _festivalShopUnlocked;
    public bool FestivalShopUnlocked { get => _festivalShopUnlocked; set => Set(ref _festivalShopUnlocked, value); }

    private bool _advancedSeedsUnlocked;
    public bool AdvancedSeedsUnlocked { get => _advancedSeedsUnlocked; set => Set(ref _advancedSeedsUnlocked, value); }

    private bool _pondUnlocked;
    public bool PondUnlocked
    {
        get => _pondUnlocked;
        set { if (Set(ref _pondUnlocked, value)) Raise(nameof(PondAvailable)); }
    }

    private int _pondUsedDay;
    public int PondUsedDay
    {
        get => _pondUsedDay;
        set { if (Set(ref _pondUsedDay, value)) Raise(nameof(PondAvailable)); }
    }

    public bool PondAvailable => PondUnlocked && PondUsedDay != TotalDay;

    private FestivalType _activeFestival = FestivalType.None;
    public FestivalType ActiveFestival { get => _activeFestival; set { Set(ref _activeFestival, value); Raise(nameof(ActiveFestivalName)); Raise(nameof(FestivalBanner)); } }
    public string FestivalBanner => ActiveFestival == FestivalType.None ? "" : $"🎉 {ActiveFestivalName}";
    public string ActiveFestivalName => ActiveFestival switch
    {
        FestivalType.Balloons => "Воздушные шары",
        FestivalType.Solstice => "Солнцестояние",
        FestivalType.FoodBattle => "Пищевое побоище",
        FestivalType.YearBirth => "Рождение года",
        _ => "—"
    };

    private bool _festivalsAllowed; // с самого начала фестиваль не может начаться
    private readonly List<PincodeRule> _pincodeRules = new();
    private readonly List<ChanceBonus> _chanceBonuses = new();
    private decimal _flatPriceBonus;
    private decimal _heatPermanentBonus; // постоянный бонус к цене растений Жары после ритуального заказа Солнцестояния
    private bool _ritualOrderIssuedThisFestival;

    private int _weedChanceReduction;       // навсегда снижает шанс всех сорняков (в п.п.)
    private bool _bigDisinfectionUsed;      // "Большое зелье дезинфекции" — 1 раз за игру
    private int _noWeedsDaysLeft;           // "Огромное зелье дезинфекции" — дней без сорняков
    private bool _festivalPotionActive;     // "Зелье фестиваля" — в следующий сезон 100% фестиваль
    private bool _victoryShown;

    public static readonly Dictionary<FestivalType, decimal> FestivalBedCost = new()
    {
        { FestivalType.Balloons, 40 },
        { FestivalType.Solstice, 65 },
        { FestivalType.FoodBattle, 90 },
        { FestivalType.YearBirth, 115 },
    };

    public int NextUpgradeIndex { get; private set; }
    public UpgradeDefinition? NextUpgrade => NextUpgradeIndex < GameData.Upgrades.Count ? GameData.Upgrades[NextUpgradeIndex] : null;

    public Func<HarvestedItem, IReadOnlyList<HarvestedItem>, HarvestedItem?>? OverflowResolver { get; set; }

    public event Action<string>? GiftReceived;

    // ---------- Всплывающее уведомление ----------
    private string _toastText = "";
    public string ToastText { get => _toastText; private set => Set(ref _toastText, value); }

    private bool _isToastVisible;
    public bool IsToastVisible { get => _isToastVisible; private set => Set(ref _isToastVisible, value); }

    private int _toastId;

    private async void RaiseGift(string message)
    {
        GiftReceived?.Invoke(message);

        ToastText = message;
        IsToastVisible = true;
        int id = ++_toastId;
        await Task.Delay(3200);
        if (id == _toastId) IsToastVisible = false;
    }

    // ---------- Часы времени в игре ----------
    public string PlayTimeText
    {
        get
        {
            var pt = PlayTime;
            return $"Время в игре: {(int)pt.TotalHours:D2}:{pt.Minutes:D2}:{pt.Seconds:D2}";
        }
    }

    // Запускает таймер, который каждую секунду обновляет время в игре (в тестах не нужен)
    public void StartClock()
    {
        if (_clock != null) return;
        _clock = new System.Timers.Timer(1000) { AutoReset = true };
        _clock.Elapsed += (_, _) => Raise(nameof(PlayTimeText));
        _clock.Start();
    }

    public event Action? VictoryAchieved;

    // ---------- Команды ----------
    public ICommand SleepCommand { get; }
    public ICommand HarvestCommand { get; }
    public ICommand ClearWeedCommand { get; }
    public ICommand BuySeedsCommand { get; }
    public ICommand UnlockPlantCommand { get; }
    public ICommand BuyUpgradeCommand { get; }
    public ICommand SellOrderCommand { get; }
    public ICommand DeclareBankruptcyCommand { get; }
    public ICommand CraftRecipeCommand { get; }

    // Команды меню и интерфейса
    public ICommand SellCommand { get; }
    public ICommand NewGameCommand { get; }
    public ICommand SaveGameCommand { get; }
    public ICommand LoadGameCommand { get; }
    public ICommand ShowResultsCommand { get; }
    public ICommand ShowPlantsCommand { get; }
    public ICommand ShowWeedsCommand { get; }
    public ICommand RequestBankruptcyCommand { get; }
    public ICommand DebugAddMoneyCommand { get; }
    public ICommand DebugEnableFestivalCommand { get; }
    public ICommand DebugDisableFestivalCommand { get; }
    public ICommand DebugSeasonCommand { get; }

    // Вложенные ViewModel для отдельных частей экрана
    public ObservableCollection<BedViewModel> BedViewModels { get; } = new();
    public ShopViewModel Shop { get; }
    public AlchemyViewModel Alchemy { get; }
    public MarketViewModel Market { get; }
    public PondViewModel Pond { get; }

    public MainViewModel() : this(null)
    {
    }

    public MainViewModel(IDialogService? dialog)
    {
        _dialog = dialog ?? new NullDialogService();
        OverflowResolver = AskWhatToThrowAway;

        Storage.CollectionChanged += (_, _) => Raise(nameof(StorageTitle));
        Beds.CollectionChanged += (_, _) => SyncBedViewModels();

        SellCommand = new RelayCommand(i => SellDirect((HarvestedItem)i!));
        NewGameCommand = new RelayCommand(_ => AskNewGame());
        SaveGameCommand = new RelayCommand(_ => SaveGameWithDialog());
        LoadGameCommand = new RelayCommand(_ => LoadGameWithDialog());
        ShowResultsCommand = new RelayCommand(_ => ShowResults());
        ShowPlantsCommand = new RelayCommand(_ => _dialog.ShowReference(ReferenceViewModel.Plants()));
        ShowWeedsCommand = new RelayCommand(_ => _dialog.ShowReference(ReferenceViewModel.Weeds()));
        RequestBankruptcyCommand = new RelayCommand(_ => AskBankruptcy());
        DebugAddMoneyCommand = new RelayCommand(_ => DebugAddMoney());
        DebugEnableFestivalCommand = new RelayCommand(_ => DebugEnableFestival());
        DebugDisableFestivalCommand = new RelayCommand(_ => DebugDisableFestival());
        DebugSeasonCommand = new RelayCommand(s => DebugSetSeason((Season)s!));

        SleepCommand = new RelayCommand(_ => Sleep());
        HarvestCommand = new RelayCommand(b => Harvest((BedSlot)b!), b => b is BedSlot bs && bs.Plant is { IsMature: true });
        ClearWeedCommand = new RelayCommand(b => ClearWeedByHand((BedSlot)b!),
            b => b is BedSlot { Weed: { } w } && w.LastHandClearDay != TotalDay);
        BuySeedsCommand = new RelayCommand(p => BuySeeds((PlantDefinition)p!));
        UnlockPlantCommand = new RelayCommand(p => UnlockPlant((PlantDefinition)p!));
        BuyUpgradeCommand = new RelayCommand(_ => BuyNextUpgrade(), _ => NextUpgrade != null && Currency >= NextUpgrade.Cost);
        SellOrderCommand = new RelayCommand(o => FulfillOrder((MarketOrder)o!));
        DeclareBankruptcyCommand = new RelayCommand(_ => DeclareBankruptcy(), _ => CanDeclareBankruptcy());
        CraftRecipeCommand = new RelayCommand(r => Craft((AlchemyRecipe)r!));

        StartNewGame();

        Shop = new ShopViewModel(this);
        Alchemy = new AlchemyViewModel(this);
        Market = new MarketViewModel(this);
        Pond = new PondViewModel(this);
        SyncBedViewModels();
    }

    // ---------- Действия, которым нужны диалоги ----------
    private HarvestedItem? AskWhatToThrowAway(HarvestedItem newItem, IReadOnlyList<HarvestedItem> storage)
    {
        var oldest = storage.FirstOrDefault();
        bool keepNew = _dialog.AskYesNo("Склад переполнен",
            $"Склад полон! Оставить новый урожай «{newItem.DisplayName}»?\n\n" +
            $"Да — оставить новый (самый старый предмет «{oldest?.DisplayName}» будет выброшен).\n" +
            "Нет — выбросить новый урожай.");
        return keepNew ? oldest : null;
    }

    private void AskNewGame()
    {
        if (_dialog.AskYesNo("Новая игра", "Начать новую игру? Текущий прогресс будет потерян, если вы его не сохранили."))
            StartNewGame();
    }

    private void AskBankruptcy()
    {
        if (!CanDeclareBankruptcy())
        {
            _dialog.ShowInfo("Банкротство", "Банкротство доступно только если нет семян и нет растущих растений.");
            return;
        }
        if (_dialog.AskYesNo("Банкротство", "Вы точно хотите объявить банкротство? Ферма будет перезапущена заново."))
            DeclareBankruptcy();
    }

    private void SaveGameWithDialog()
    {
        var path = _dialog.AskSavePath();
        if (path == null) return;
        try
        {
            SaveToFile(path);
            _dialog.ShowInfo("Сохранение", "Игра сохранена.");
        }
        catch (Exception ex)
        {
            _dialog.ShowInfo("Ошибка", $"Не удалось сохранить: {ex.Message}");
        }
    }

    private void LoadGameWithDialog()
    {
        var path = _dialog.AskOpenPath();
        if (path == null) return;
        try
        {
            LoadFromFile(path);
            _dialog.ShowInfo("Загрузка", "Игра загружена.");
        }
        catch (Exception ex)
        {
            _dialog.ShowInfo("Ошибка", $"Не удалось загрузить: {ex.Message}");
        }
    }

    private void ShowResults()
    {
        try
        {
            _dialog.ShowResults(new ResultsViewModel(SaveRepository.GetResults()));
        }
        catch (Exception ex)
        {
            _dialog.ShowInfo("Ошибка", $"Не удалось прочитать результаты: {ex.Message}");
        }
    }

    // Для каждой грядки-модели держим свою ViewModel для экрана
    private void SyncBedViewModels()
    {
        foreach (var vm in BedViewModels.Where(v => !Beds.Contains(v.Slot)).ToList())
        {
            vm.Dispose();
            BedViewModels.Remove(vm);
        }
        foreach (var slot in Beds)
        {
            if (BedViewModels.All(v => v.Slot != slot))
                BedViewModels.Add(new BedViewModel(this, _dialog, slot));
        }
    }

    private void CheckVictory()
    {
        if (_victoryShown || _currency < GameData.WinGoal) return;
        _victoryShown = true;
        RecordResult("Победа");
        VictoryAchieved?.Invoke();
        _dialog.ShowInfoLater("Победа!",
            $"Вы заработали {Fmt.Money(GameData.WinGoal)} монет!\n\nФастфудный завод закрыт, а Аманда создала лучшую экологичную ферму сладостей. Победа!\n\nМожно продолжить играть.");
    }

    // Результат игры записывается в таблицу GameResults базы данных SQLite
    private void RecordResult(string outcome)
    {
        try
        {
            SaveRepository.AddResult(new GameResult
            {
                FinishedAt = DateTime.UtcNow,
                Outcome = outcome,
                Currency = Currency,
                TotalDay = TotalDay,
                Year = Year,
                PlaySeconds = PlayTime.TotalSeconds
            });
        }
        catch (Exception ex)
        {
            AddLog($"Не удалось записать результат в базу данных: {ex.Message}");
        }
    }

    // ---------- Инициализация / банкротство ----------
    public void StartNewGame()
    {
        Beds.Clear();
        Beds.Add(new BedSlot(0));

        Storage.Clear();
        StorageCapacity = 5;

        Orders.Clear();
        MaxOrders = 1;

        SeedStocks.Clear();
        var cherry = GameData.BasePlants.First(p => p.Name == "Карамельная вишня");
        SeedStocks.Add(new SeedStock(cherry, 5));

        UnlockedPlantDefs.Clear();
        UnlockedPlantDefs.Add(cherry);

        Currency = 0;
        TotalDay = 1;
        DayInSeason = 1;
        CurrentSeason = Season.Blossom;
        Year = 0;
        AlchemyUnlocked = false;
        AlchemyBookLevel = 0;
        FestivalShopUnlocked = false;
        AdvancedSeedsUnlocked = false;
        PondUnlocked = false;
        PondUsedDay = 0;
        ActiveFestival = FestivalType.None;
        _festivalsAllowed = false;
        _pincodeRules.Clear();
        _chanceBonuses.Clear();
        _flatPriceBonus = 0;
        _heatPermanentBonus = 0;
        _weedChanceReduction = 0;
        _bigDisinfectionUsed = false;
        _noWeedsDaysLeft = 0;
        _festivalPotionActive = false;
        _victoryShown = false;
        _ritualOrderIssuedThisFestival = false;
        _purchasedFestivalBedTypes.Clear();
        FestivalBedsChanged?.Invoke();
        NextUpgradeIndex = 0;
        Raise(nameof(NextUpgrade));
        Raise(PotionStateChanged);

        Consumables.Clear();

        _sessionStartUtc = DateTime.UtcNow;
        _priorPlayTime = TimeSpan.Zero;

        Log.Clear();
        AddLog("Новая ферма начата. Заработайте 100000, чтобы закрыть фастфудный завод!");
        RefreshOrders();
    }

    private bool CanDeclareBankruptcy()
    {
        bool hasSeeds = SeedStocks.Any(s => s.Count > 0);
        bool hasGrowing = Beds.Any(b => b.Plant != null);
        return !hasSeeds && !hasGrowing;
    }

    private void DeclareBankruptcy()
    {
        RecordResult("Банкротство");
        StartNewGame();
        AddLog("Объявлено банкротство. Ферма перезапущена.");
    }

    // ---------- Пинкод / посадка ----------
    public string GeneratePincode(int digits)
    {
        var code = string.Concat(Enumerable.Range(0, digits).Select(_ => _rng.Next(0, 10)));
        return code;
    }

    public int EffectivePincodeDigits(PlantDefinition def)
    {
        int digits = def.PincodeDigits;
        foreach (var rule in _pincodeRules)
        {
            bool applies = rule.Compare switch
            {
                PincodeCompare.Always => true,
                PincodeCompare.LessOrEqual => digits <= rule.Threshold,
                PincodeCompare.GreaterOrEqual => digits >= rule.Threshold,
                _ => false
            };
            if (applies) digits = Math.Max(0, digits + rule.Delta);
        }
        return digits;
    }

    public bool TryPlant(BedSlot bed, PlantDefinition def, string expectedPincode, string enteredPincode)
    {
        if (!bed.IsEmpty) { AddLog("Грядка уже занята."); return false; }
        if (bed.PendingMessage != null) { AddLog("Сначала нажмите «Ок» на грядке."); return false; }

        // Сажать можно любое растение, на которое есть семена (в т.ч. фестивальные, купленные заранее) —
        // отдельная проверка "открыто ли" не нужна, её уже прошёл момент покупки семян.
        var stock = SeedStocks.FirstOrDefault(s => s.Definition == def);
        if (stock == null || stock.Count <= 0) { AddLog("Нет семян этого вида."); return false; }

        if (enteredPincode != expectedPincode)
        {
            AddLog("Неверный пинкод. Посадка не удалась.");
            return false;
        }

        bool inSeason = def.IsInSeason(CurrentSeason)
                         || (bed.SpecialSeasonBed != FestivalType.None && def.FestivalSource == bed.SpecialSeasonBed)
                         || IsFoodBattleBonusPlant(def);

        // Не в сезон: растёт в 2 раза дольше и портится в 2 раза быстрее.
        int growth = def.GrowthDays * (inSeason ? 1 : 2);
        int spoil = inSeason ? def.SpoilDays : Math.Max(1, (int)Math.Ceiling(def.SpoilDays / 2.0));

        // Фестиваль "Воздушные шары": все растения растут на 1 день меньше.
        if (ActiveFestival == FestivalType.Balloons) growth = Math.Max(1, growth - 1);
        // Фестиваль "Солнцестояние": растения портятся на 1 день быстрее.
        if (ActiveFestival == FestivalType.Solstice) spoil = Math.Max(1, spoil - 1);

        bed.Plant = new PlantInstance(def, growth, spoil);

        // Злаки: с шансом x% семена не тратятся.
        bool seedSaved = def.Class == PlantClass.Cereal && _rng.NextDouble() * 100 < def.ClassValue;
        if (seedSaved)
        {
            AddLog($"Посажено: {def.Name} (грядка {bed.Index + 1}). Повезло — семена не потратились!");
            RaiseGift($"🌾 Злаки: семена «{def.Name}» не потрачены!");
        }
        else
        {
            stock.Count--;
            AddLog($"Посажено: {def.Name} (грядка {bed.Index + 1}).");
        }

        RecalculateNeighborEffects();
        return true;
    }

    private bool IsFoodBattleBonusPlant(PlantDefinition def) =>
        ActiveFestival == FestivalType.FoodBattle && (def.Name == "Ирисочный томат" || def.Name == "Желейный томат");

    private void RecalculateNeighborEffects()
    {
        for (int i = 0; i < Beds.Count; i++)
        {
            var plant = Beds[i].Plant;
            if (plant == null) continue;

            var neighbors = new List<PlantInstance>();
            if (i > 0 && Beds[i - 1].Plant != null) neighbors.Add(Beds[i - 1].Plant!);
            if (i < Beds.Count - 1 && Beds[i + 1].Plant != null) neighbors.Add(Beds[i + 1].Plant!);

            int growthReduction = 0;
            int spoilBonus = 0;

            if (plant.Definition.Class == PlantClass.Fruit
                && neighbors.Count(n => n.Definition.Class == PlantClass.Fruit) >= 2)
                growthReduction = plant.Definition.ClassValue;

            if (plant.Definition.Class is PlantClass.Fruit or PlantClass.Vegetable)
                spoilBonus = neighbors.Where(n => n.Definition.Class == PlantClass.Flower).Sum(n => n.Definition.ClassValue);

            plant.SetNeighborEffects(growthReduction, spoilBonus);
        }
    }

    // ---------- Ход дня ----------
    public void Sleep()
    {
        TotalDay++;
        bool noWeedsToday = _noWeedsDaysLeft > 0;

        foreach (var bed in Beds)
        {
            if (!noWeedsToday) TickWeedSpawn(bed);

            var plant = bed.Plant;
            if (plant != null)
            {
                if (!plant.IsMature)
                {
                    plant.DaysGrown++;
                    if (plant.IsMature && bed.Weed?.Definition.HasEffect(WeedEffectType.SpoilOnMature) == true)
                    {
                        plant.DaysSpoiling = plant.TotalSpoilDays;
                        AddLog($"«{bed.Weed!.Definition.Name}» — растение на грядке {bed.Index + 1} сразу испортилось, едва вырастя!");
                    }
                }
                else
                {
                    plant.DaysSpoiling++;
                }
            }

            bed.TickPoison();
        }

        if (!noWeedsToday) SpreadWeeds();
        if (_noWeedsDaysLeft > 0)
        {
            _noWeedsDaysLeft--;
            Raise(PotionStateChanged);
        }

        AdvanceSeasonIfNeeded();
        RecalculateNeighborEffects();
        ProcessFestivalDailyEffects();
        RefreshOrders();
        AddLog($"Наступил день {TotalDay} ({CurrentSeasonName}, день {DayInSeason}/{GameData.DaysPerSeason}).");
    }

    private void ProcessFestivalDailyEffects()
    {
        switch (ActiveFestival)
        {
            case FestivalType.Solstice:
                if (!_ritualOrderIssuedThisFestival)
                {
                    IssueSolsticeRitualOrder();
                    _ritualOrderIssuedThisFestival = true;
                }
                break;

            case FestivalType.FoodBattle:
                // Доп. слоты на доске ("+3 объявления, по 4-7 растений") обрабатываются лимитом в RefreshOrders() —
                // здесь ничего вручную не добавляем, чтобы объявления не копились бесконечно изо дня в день.
                break;

            case FestivalType.YearBirth:
                bool lastDay = DayInSeason == GameData.DaysPerSeason;
                if (lastDay)
                {
                    Currency += 100;
                    AddLog("Рождение года: покупатели дарят вам 100 монет напоследок!");
                    RaiseGift("🎁 Прощальный подарок: +100 монет!");
                }
                else if (_rng.NextDouble() < 0.40)
                {
                    if (_rng.NextDouble() < 0.5)
                    {
                        decimal gift = _rng.Next(5, 21);
                        Currency += gift;
                        AddLog($"Подарок от покупателей: +{Fmt.Money(gift)} монет!");
                        RaiseGift($"🎁 Подарок от покупателей: +{Fmt.Money(gift)} монет!");
                    }
                    else
                    {
                        var frostPool = UnlockedPlantDefs.Where(p => p.IsInSeason(Season.Frost)).ToList();
                        if (frostPool.Count > 0)
                        {
                            var def = frostPool[_rng.Next(frostPool.Count)];
                            var stock = SeedStocks.FirstOrDefault(s => s.Definition == def);
                            if (stock == null) { stock = new SeedStock(def, 0); SeedStocks.Add(stock); }
                            int amount = _rng.Next(2, 5);
                            stock.Count += amount;
                            AddLog($"Подарок от покупателей: {amount} семян «{def.Name}»!");
                            RaiseGift($"🎁 Подарок от покупателей: {amount} семян «{def.Name}»!");
                        }
                    }
                }
                break;
        }
    }

    private void IssueSolsticeRitualOrder()
    {
        var heatPlants = UnlockedPlantDefs.Where(p => p.IsInSeason(Season.Heat)).ToList();
        if (heatPlants.Count == 0) return;

        var requirements = heatPlants.ToDictionary(p => p.ItemName, _ => 2);
        Orders.Add(new MarketOrder
        {
            PlantName = "Ритуальное объявление (все растения Жары)",
            Quantity = requirements.Values.Sum(),
            Reward = 100,
            IsRitual = true,
            DayCreated = TotalDay,
            MultiRequirements = requirements
        });
        AddLog("Солнцестояние: появилось огромное ритуальное объявление на доске!");
    }

    private void AdvanceSeasonIfNeeded()
    {
        DayInSeason++;
        if (DayInSeason > GameData.DaysPerSeason)
        {
            DayInSeason = 1;
            var next = (Season)(((int)CurrentSeason + 1) % 4);
            if (next == Season.Blossom) Year++;
            CurrentSeason = next;

            var previousFestival = ActiveFestival;

            // "Зелье фестиваля" гарантирует фестиваль в следующем сезоне.
            bool forced = _festivalPotionActive;
            if (forced || (_festivalsAllowed && _rng.NextDouble() < GameData.FestivalChance))
            {
                ActiveFestival = CurrentSeason switch
                {
                    Season.Blossom => FestivalType.Balloons,
                    Season.Heat => FestivalType.Solstice,
                    Season.Decay => FestivalType.FoodBattle,
                    Season.Frost => FestivalType.YearBirth,
                    _ => FestivalType.None
                };
                AddLog($"Начался фестиваль: {ActiveFestivalName}!");
            }
            else
            {
                ActiveFestival = FestivalType.None;
            }
            if (forced)
            {
                _festivalPotionActive = false; // с началом сезона зелье снова можно сварить
                Raise(PotionStateChanged);
            }

            _ritualOrderIssuedThisFestival = false;
            _festivalsAllowed = true; // после первого прожитого сезона фестивали разрешены

            if (previousFestival == FestivalType.FoodBattle && ActiveFestival != FestivalType.FoodBattle)
                TrimFoodBattleOrders();

            ClearAllWeeds();

            // Доска закупок сразу перенастраивается на растения нового сезона.
            Orders.Clear();
            RefreshOrders();
        }
    }

    private void ClearAllWeeds()
    {
        foreach (var bed in Beds)
        {
            if (bed.Weed != null)
            {
                AddLog($"Сорняк «{bed.Weed.Definition.Name}» на грядке {bed.Index + 1} пропал вместе со сменой сезона.");
                bed.Weed = null;
            }
        }
    }

    private void TrimFoodBattleOrders()
    {
        var stale = Orders.Where(o => o.IsFoodBattleBonus).ToList();
        foreach (var o in stale) Orders.Remove(o);
        if (stale.Count > 0) AddLog($"Пищевое побоище закончилось — {stale.Count} крупных объявлений исчезло с доски.");
    }

    // ---------- Сорняки ----------
    private void TickWeedSpawn(BedSlot bed)
    {
        if (bed.Plant == null || bed.Weed != null) return;

        // Новые сорняки появляются только начиная с указанного года (Year считается с 0).
        foreach (var weedDef in GameData.Weeds.Where(w => w.Season == CurrentSeason && Year + 1 >= w.MinYear))
        {
            if (bed.IsProtectedFrom(weedDef.Name)) continue;

            double chance = Math.Max(0, weedDef.ChancePercent - _weedChanceReduction) / 100.0;
            if (_rng.NextDouble() < chance)
            {
                SpawnWeed(bed, weedDef);
                break;
            }
        }
    }

    private void SpawnWeed(BedSlot bed, WeedDefinition weedDef)
    {
        PlaceWeed(bed, weedDef);
        AddLog($"На грядке {bed.Index + 1} появился сорняк: {weedDef.Name}!");

        // Овиватель: дополнительно появляется на нескольких случайных грядках, даже пустых.
        if (weedDef.HasEffect(WeedEffectType.AppearsOnRandomBeds) && weedDef.ExtraBeds > 0)
        {
            var candidates = Beds.Where(b => b != bed && b.Weed == null && !b.IsProtectedFrom(weedDef.Name)).ToList();
            for (int i = 0; i < weedDef.ExtraBeds && candidates.Count > 0; i++)
            {
                var target = candidates[_rng.Next(candidates.Count)];
                candidates.Remove(target);
                PlaceWeed(target, weedDef);
                AddLog($"«{weedDef.Name}» также появился на грядке {target.Index + 1}!");
            }
        }
    }

    private void PlaceWeed(BedSlot bed, WeedDefinition weedDef)
    {
        bed.Weed = new WeedInstance(weedDef);
        var plant = bed.Plant;
        if (plant == null) return;

        // Сорняк может нести сразу несколько эффектов одновременно (напр. Вьюн: ускоряет порчу И блокирует сбор).
        foreach (var effect in weedDef.Effects)
        {
            switch (effect)
            {
                case WeedEffectType.SpeedSpoilSelf:
                    plant.EffectiveSpoilDays = Math.Max(1, plant.EffectiveSpoilDays - weedDef.Magnitude);
                    break;
                case WeedEffectType.SpeedSpoilAll:
                    foreach (var b in Beds)
                        if (b.Plant != null) b.Plant.EffectiveSpoilDays = Math.Max(1, b.Plant.EffectiveSpoilDays - weedDef.Magnitude);
                    break;
                case WeedEffectType.ExtendGrowth:
                    plant.EffectiveGrowthDays += weedDef.Magnitude;
                    break;
                case WeedEffectType.Destroy:
                    bed.Plant = null;
                    bed.Weed = null; // сорняк уничтожил растение и исчез вместе с ним
                    bed.PendingMessage = $"Растение съедено {weedDef.InstrumentalName ?? weedDef.Name}";
                    return;
                    // ReducePrice, BlockHarvest, SpoilOnMature, Spread, AppearsOnRandomBeds — учитываются в других местах
            }
        }
    }

    private void SpreadWeeds()
    {
        var sources = Beds.Where(b => b.Weed?.Definition.HasEffect(WeedEffectType.Spread) == true).ToList();
        foreach (var source in sources)
        {
            var def = source.Weed!.Definition;
            if (_rng.NextDouble() * 100 >= def.SpreadChancePercent) continue;

            int idx = Beds.IndexOf(source);
            var targets = new List<BedSlot>();
            if (idx > 0) targets.Add(Beds[idx - 1]);
            if (idx < Beds.Count - 1) targets.Add(Beds[idx + 1]);
            targets = targets.Where(t => t.Weed == null && !t.IsProtectedFrom(def.Name)).ToList();
            if (targets.Count == 0) continue;

            var target = targets[_rng.Next(targets.Count)];
            PlaceWeed(target, def);
            AddLog($"«{def.Name}» распространился с грядки {source.Index + 1} на грядку {target.Index + 1}!");
        }
    }

    public void AcknowledgeMessage(BedSlot bed) => bed.PendingMessage = null;

    public void ClearWeedByHand(BedSlot bed)
    {
        var weed = bed.Weed;
        if (weed == null) return;

        if (weed.LastHandClearDay == TotalDay)
        {
            AddLog("На сегодня вы уже потрудились над этим сорняком — приходите завтра (после сна).");
            return;
        }

        weed.LastHandClearDay = TotalDay;
        weed.HandDaysDone++;
        AddLog($"Сорняк «{weed.Definition.Name}» на грядке {bed.Index + 1}: {weed.HandDaysDone}/{weed.Definition.HandClearDays} дн. очистки.");

        if (weed.IsCleared)
        {
            AddLog($"Сорняк «{weed.Definition.Name}» полностью убран с грядки {bed.Index + 1}.");
            bed.Weed = null;
        }
    }

    // ---------- Сбор урожая ----------
    public void Harvest(BedSlot bed)
    {
        var plant = bed.Plant;
        if (plant == null || !plant.IsMature) return;

        if (bed.Weed?.Definition.HasEffect(WeedEffectType.BlockHarvest) == true)
        {
            AddLog("Сбор заблокирован сорняком — сначала уберите его.");
            return;
        }

        bool spoiled = plant.IsSpoiled;
        HarvestedItem item;
        if (spoiled)
        {
            if (plant.Definition.RotBecomesAlchemyItem)
                item = new HarvestedItem { PlantName = plant.Definition.RotItemName!, Price = 0, IsRot = false, IsAlchemyItem = true };
            else
                item = new HarvestedItem { PlantName = plant.Definition.ItemName, Price = 0, IsRot = true };
        }
        else
        {
            decimal price = GetSalePrice(bed, plant);
            item = new HarvestedItem { PlantName = plant.Definition.ItemName, Price = price };
        }

        AddToStorage(item);

        // Овощные: шанс x% получить дополнительно 1 растение (только с не испорченного урожая).
        if (!spoiled && plant.Definition.Class == PlantClass.Vegetable && _rng.NextDouble() * 100 < plant.Definition.ClassValue)
        {
            if (Storage.Count < StorageCapacity)
            {
                Storage.Add(new HarvestedItem { PlantName = item.PlantName, Price = item.Price });
                AddLog($"Овощные: бонус — ещё 1 «{item.PlantName}»!");
                RaiseGift($"🥕 Овощные: получен дополнительный «{item.PlantName}»!");
            }
            else
            {
                AddLog($"Овощные: бонусный «{item.PlantName}» не поместился на склад.");
            }
        }

        plant.HarvestsDone++;
        if (plant.HarvestsDone < plant.Definition.MaxHarvests)
        {
            // Растение НЕ проходит полный цикл роста заново — оно просто заблокировано
            // до следующего дня (одно "Спать" — и оно снова готово к сбору).
            plant.ResetMaturity();
            plant.DaysGrown = Math.Max(0, plant.TotalGrowthDays - 1);
            plant.DaysSpoiling = 0;
            AddLog($"Собрано {item.DisplayName}. Растение на грядке {bed.Index + 1} будет готово к следующему сбору завтра.");
        }
        else
        {
            bed.Plant = null;
            AddLog($"Собрано {item.DisplayName}. Растение на грядке {bed.Index + 1} исчезло.");
        }

        RecalculateNeighborEffects();
    }

    private decimal GetSalePrice(BedSlot bed, PlantInstance plant)
    {
        decimal price = plant.Definition.BasePrice;

        if (bed.Weed?.Definition.HasEffect(WeedEffectType.ReducePrice) == true)
            price = Math.Max(0, price - bed.Weed.Definition.Magnitude);

        if (plant.Definition.PriceBonusPerSpoilDays > 0)
            price += (plant.DaysSpoiling / 2) * plant.Definition.PriceBonusPerSpoilDays;

        if (ActiveFestival == FestivalType.Balloons) price += 3;
        if (ActiveFestival == FestivalType.Solstice) price += 3;
        if (plant.Definition.IsInSeason(Season.Heat)) price += _heatPermanentBonus;

        price += _flatPriceBonus;
        foreach (var bonus in _chanceBonuses)
            if (_rng.NextDouble() < bonus.Chance) price += bonus.Amount;

        return price;
    }

    private void AddToStorage(HarvestedItem item)
    {
        if (Storage.Count < StorageCapacity)
        {
            Storage.Add(item);
            return;
        }

        var replace = OverflowResolver?.Invoke(item, Storage);
        if (replace != null)
        {
            Storage.Remove(replace);
            Storage.Add(item);
            AddLog($"Склад полон: {replace.DisplayName} выброшен ради {item.DisplayName}.");
        }
        else
        {
            AddLog($"Склад полон: {item.DisplayName} пришлось выбросить.");
        }
    }

    // ---------- Пруд ----------
    public void TakeWaterBottle()
    {
        if (!PondAvailable) { AddLog(PondUnlocked ? "Сегодня пруд уже использован." : "Пруд ещё не открыт."); return; }
        if (Storage.Count >= StorageCapacity) { AddLog("Склад полон — некуда положить бутылку воды."); return; }

        Storage.Add(new HarvestedItem { PlantName = "Бутылка воды", Price = 1 });
        PondUsedDay = TotalDay;
        AddLog("Набрана бутылка воды из пруда.");
    }

    public void WaterPlant(BedSlot bed)
    {
        if (!PondAvailable) { AddLog(PondUnlocked ? "Сегодня пруд уже использован." : "Пруд ещё не открыт."); return; }
        if (bed.Plant == null || bed.Plant.IsMature) { AddLog("Поливать можно только растущее растение."); return; }

        bed.Plant.EffectiveGrowthDays = Math.Max(1, bed.Plant.EffectiveGrowthDays - 1);
        PondUsedDay = TotalDay;
        AddLog($"Растение на грядке {bed.Index + 1} полито водой из пруда: рост сокращён на 1 день.");
    }

    // ---------- Доска закупок ----------
    private decimal EstimatePlantPrice(PlantDefinition def)
    {
        decimal price = def.BasePrice + _flatPriceBonus;
        if (def.IsInSeason(Season.Heat)) price += _heatPermanentBonus;
        foreach (var bonus in _chanceBonuses)
            price += (decimal)bonus.Chance * bonus.Amount; // ожидаемая величина случайного бонуса
        return price;
    }

    private List<string> AvailableOrderGoods()
    {
        var goods = new List<string>();
        if (AlchemyUnlocked) goods.Add("Вафельный набор");
        if (AlchemyBookLevel >= 2)
        {
            goods.Add("Вишнёвый кекс");
            goods.Add("Набор на Хелоуин");
        }
        return goods;
    }

    private void RefreshOrders()
    {
        bool foodBattle = ActiveFestival == FestivalType.FoodBattle;
        int effectiveMax = MaxOrders + (foodBattle ? 3 : 0); // "+3 объявления" на время Пищевого побоища

        // Ритуальное объявление Солнцестояния не считается обычным слотом.
        while (Orders.Count(o => !o.IsRitual) < effectiveMax)
        {
            var pool = UnlockedPlantDefs.Where(p => p.IsInSeason(CurrentSeason) || IsFoodBattleBonusPlant(p)).ToList();
            if (pool.Count == 0) pool = UnlockedPlantDefs.ToList();
            if (pool.Count == 0) break;

            var def = pool[_rng.Next(pool.Count)];
            int qty = foodBattle ? _rng.Next(4, 8) : _rng.Next(1, 4);
            decimal unitPrice = EstimatePlantPrice(def);
            decimal reward = foodBattle ? unitPrice * qty + qty * 2 : unitPrice * qty + qty;

            // Иногда заказ требует ещё и изготовленный товар — доплата зависит от его цены
            // (Вафельный набор дешевле, поэтому и доплата за него меньше, чем за кекс/Хелоуин-набор).
            var goods = AvailableOrderGoods();
            string? extra = goods.Count > 0 && _rng.NextDouble() < 0.05 ? goods[_rng.Next(goods.Count)] : null;
            if (extra != null && GameData.CraftedGoodPrices.TryGetValue(extra, out var extraBasePrice))
                reward += extraBasePrice + _rng.Next(0, 3); // +[цена товара .. цена товара + 2]

            Orders.Add(new MarketOrder
            {
                PlantName = def.ItemName,
                Quantity = qty,
                Reward = reward,
                DayCreated = TotalDay,
                IsFoodBattleBonus = foodBattle,
                ExtraItemName = extra,
            });
        }
    }

    public void FulfillOrder(MarketOrder order)
    {
        if (order.MultiRequirements != null)
        {
            foreach (var (name, qty) in order.MultiRequirements)
            {
                int have = Storage.Count(i => i.PlantName == name && !i.IsRot);
                if (have < qty)
                {
                    AddLog($"Недостаточно «{name}» для ритуального объявления ({have}/{qty}).");
                    return;
                }
            }

            foreach (var (name, qty) in order.MultiRequirements)
            {
                var toRemove = Storage.Where(i => i.PlantName == name && !i.IsRot).Take(qty).ToList();
                foreach (var item in toRemove) Storage.Remove(item);
            }

            _heatPermanentBonus += 1;
            Orders.Remove(order);
            AddLog($"Ритуальное объявление выполнено! +{Fmt.Money(order.Reward)} монет, растения Жары теперь дороже навсегда.");
            Currency += order.Reward;
            RefreshOrders();
            return;
        }

        var matching = Storage.Where(i => i.PlantName == order.PlantName && !i.IsRot).ToList();
        if (matching.Count < order.Quantity)
        {
            AddLog("Недостаточно товара на складе для этого заказа.");
            return;
        }

        HarvestedItem? extraItem = null;
        if (order.ExtraItemName != null)
        {
            extraItem = Storage.FirstOrDefault(i => i.PlantName == order.ExtraItemName && !i.IsRot);
            if (extraItem == null)
            {
                AddLog($"Для этого заказа нужен ещё и «{order.ExtraItemName}» со склада.");
                return;
            }
        }

        foreach (var item in matching.Take(order.Quantity))
            Storage.Remove(item);
        if (extraItem != null) Storage.Remove(extraItem);

        Orders.Remove(order);
        AddLog($"Заказ выполнен: {order}. +{Fmt.Money(order.Reward)} монет.");
        Currency += order.Reward;
        RefreshOrders();
    }

    public void SellDirect(HarvestedItem item)
    {
        if (item.IsRot)
        {
            AddLog("Гниль продать нельзя.");
            return;
        }
        Storage.Remove(item);
        AddLog($"Продано: {item.DisplayName} за {Fmt.Money(item.Price)}.");
        Currency += item.Price;
    }

    // ---------- Магазин ----------
    public void BuySeeds(PlantDefinition def)
    {
        bool availableViaFestival = def.IsFestivalExclusive && FestivalShopUnlocked && def.FestivalSource == ActiveFestival;
        if (!UnlockedPlantDefs.Contains(def) && !availableViaFestival)
        {
            AddLog(def.IsFestivalExclusive
                ? $"{def.Name} продаётся только во время фестиваля «{GameData.SeasonNames[def.Seasons[0]]}»."
                : $"{def.Name} нужно сначала открыть.");
            return;
        }
        if (Currency < def.SeedPrice) { AddLog("Недостаточно монет."); return; }

        Currency -= def.SeedPrice;
        var stock = SeedStocks.FirstOrDefault(s => s.Definition == def);
        if (stock == null)
        {
            stock = new SeedStock(def, 0);
            SeedStocks.Add(stock);
        }
        stock.Count += 5;
        AddLog($"Куплено 5 семян: {def.Name}.");
    }

    public void UnlockPlant(PlantDefinition def)
    {
        if (UnlockedPlantDefs.Contains(def)) return;
        if (def.RequiresAdvancedSeeds && !AdvancedSeedsUnlocked)
        {
            AddLog($"«{def.Name}» открывается только после улучшения «Продвинутый набор семян».");
            return;
        }
        if (Currency < def.UnlockPrice) { AddLog("Недостаточно монет для открытия."); return; }

        Currency -= def.UnlockPrice;
        UnlockedPlantDefs.Add(def);
        AddLog($"Открыто новое растение: {def.Name}!");
    }

    public void BuyNextUpgrade()
    {
        var upg = NextUpgrade;
        if (upg == null || Currency < upg.Cost) return;

        Currency -= upg.Cost;
        switch (upg.Effect)
        {
            case UpgradeEffect.AddBed:
                Beds.Add(new BedSlot(Beds.Count));
                break;
            case UpgradeEffect.PriceChanceBonus:
                _chanceBonuses.Add(new ChanceBonus(upg.DoubleParam, upg.IntParam));
                break;
            case UpgradeEffect.FlatPriceBonus:
                _flatPriceBonus += upg.IntParam;
                break;
            case UpgradeEffect.UnlockAlchemyShop:
                AlchemyUnlocked = true;
                if (AlchemyBookLevel < 1) AlchemyBookLevel = 1;
                break;
            case UpgradeEffect.ChangePincode:
                _pincodeRules.Add(new PincodeRule(upg.Compare, upg.Threshold, upg.Delta));
                _flatPriceBonus += upg.IntParam; // у комбинированного улучшения есть ещё и +к цене
                break;
            case UpgradeEffect.AddMarketOrderSlot:
                MaxOrders++;
                RefreshOrders();
                break;
            case UpgradeEffect.AddStorageSlots:
                StorageCapacity += upg.IntParam;
                break;
            case UpgradeEffect.UnlockFestivalShop:
                FestivalShopUnlocked = true;
                break;
            case UpgradeEffect.UnlockPond:
                PondUnlocked = true;
                break;
            case UpgradeEffect.UnlockAlchemyBook:
                AlchemyBookLevel = Math.Max(AlchemyBookLevel, upg.IntParam);
                break;
            case UpgradeEffect.UnlockAdvancedSeeds:
                AdvancedSeedsUnlocked = true;
                break;
        }

        NextUpgradeIndex++;
        Raise(nameof(NextUpgrade));
        AddLog($"Куплено улучшение: {upg.Description}.");
    }

    // ---------- Алхимия ----------
    public string? GetRecipeBlockReason(AlchemyRecipe recipe)
    {
        if (recipe.Book > AlchemyBookLevel) return "Сборник рецептов ещё не открыт";
        switch (recipe.Name)
        {
            case "Большое зелье дезинфекции":
                if (_bigDisinfectionUsed) return "Уже использовано (можно только 1 раз за всю игру)";
                break;
            case "Зелье фестиваля":
                if (_festivalPotionActive) return "Действует — недоступно до начала следующего сезона";
                break;
        }
        return null;
    }

    public void Craft(AlchemyRecipe recipe)
    {
        if (!AlchemyUnlocked) { AddLog("Алхимическая лавка ещё не открыта."); return; }

        var block = GetRecipeBlockReason(recipe);
        if (block != null) { AddLog($"{recipe.Name}: {block}."); return; }

        foreach (var (name, qty) in recipe.Ingredients)
        {
            int have = Storage.Count(i => i.MatchesIngredient(name));
            if (have < qty) { AddLog($"Не хватает ингредиента: {name}."); return; }
        }

        foreach (var (name, qty) in recipe.Ingredients)
        {
            var toRemove = Storage.Where(i => i.MatchesIngredient(name)).Take(qty).ToList();
            foreach (var it in toRemove) Storage.Remove(it);
        }

        switch (recipe.Name)
        {
            // Глобальные зелья действуют сразу при изготовлении.
            case "Большое зелье дезинфекции":
                _weedChanceReduction += 1;
                _bigDisinfectionUsed = true;
                AddLog("Большое зелье дезинфекции: шанс появления всех сорняков навсегда снижен на 1%.");
                break;
            case "Огромное зелье дезинфекции":
                _noWeedsDaysLeft = 10;
                AddLog("Огромное зелье дезинфекции: следующие 10 дней сорняки не появятся.");
                break;
            case "Зелье фестиваля":
                _festivalPotionActive = true;
                AddLog("Зелье фестиваля: в следующем сезоне гарантированно будет фестиваль.");
                break;

            default:
                if (GameData.CraftedGoodPrices.TryGetValue(recipe.Name, out var price))
                {
                    // Товар — отправляется прямо на склад, им можно закрывать заказы или продать.
                    AddToStorage(new HarvestedItem { PlantName = recipe.Name, Price = price });
                }
                else
                {
                    var stock = Consumables.FirstOrDefault(c => c.Name == recipe.Name);
                    if (stock == null)
                    {
                        stock = new ConsumableStock { Name = recipe.Name };
                        Consumables.Add(stock);
                    }
                    stock.Count++;
                }
                AddLog($"Создано: {recipe.Name} ({recipe.Description}).");
                break;
        }

        Raise(PotionStateChanged);
    }

    public void UseConsumable(BedSlot bed, string consumableName)
    {
        var stock = Consumables.FirstOrDefault(c => c.Name == consumableName && c.Count > 0);
        if (stock == null) { AddLog($"Нет в запасе: {consumableName}."); return; }

        switch (consumableName)
        {
            case "Удобрение":
                if (bed.Plant == null || bed.Plant.IsMature) { AddLog("Удобрение можно применить только к растущему растению."); return; }
                if (bed.Plant.LastFertilizedDay == TotalDay) { AddLog("Это растение уже удобряли сегодня — приходите завтра."); return; }
                bed.Plant.EffectiveGrowthDays = Math.Max(1, bed.Plant.EffectiveGrowthDays - 1);
                bed.Plant.LastFertilizedDay = TotalDay;
                AddLog($"Удобрение применено на грядке {bed.Index + 1}: рост сокращён на 1 день.");
                break;

            case "Хорошее удобрение":
                if (bed.Plant == null || bed.Plant.IsMature) { AddLog("Удобрение можно применить только к растущему растению."); return; }
                if (bed.Plant.LastFertilizedDay == TotalDay) { AddLog("Это растение уже удобряли сегодня — приходите завтра."); return; }
                bed.Plant.EffectiveGrowthDays = Math.Max(1, bed.Plant.EffectiveGrowthDays - 3);
                bed.Plant.LastFertilizedDay = TotalDay;
                AddLog($"Хорошее удобрение применено на грядке {bed.Index + 1}: рост сокращён на 3 дня.");
                break;

            case "Базовая отрава":
            case "Продвинутая отрава":
            case "Лучшая отрава":
                int days = GameData.PoisonDuration[consumableName];
                bed.SetPoison(consumableName, days);
                AddLog($"Грядка {bed.Index + 1} защищена на {days} дней от любых сорняков.");

                // Отрава действует немедленно: если на грядке уже есть сорняк, он сразу убирается.
                if (bed.Weed != null)
                {
                    AddLog($"«{bed.Weed.Definition.Name}» на грядке {bed.Index + 1} мгновенно уничтожен отравой.");
                    bed.Weed = null;
                }
                break;

            default:
                AddLog($"У «{consumableName}» пока нет применения на грядке.");
                return;
        }

        stock.Count--;
    }

    // ---------- Фестивальная лавка: грядки под сезон фестиваля (по одной на каждый фестиваль за игру) ----------
    private readonly HashSet<FestivalType> _purchasedFestivalBedTypes = new();

    public bool IsFestivalBedPurchased(FestivalType type) => _purchasedFestivalBedTypes.Contains(type);

    public event Action? FestivalBedsChanged;

    public void BuyFestivalBed()
    {
        if (!FestivalShopUnlocked) { AddLog("Магазинчик фестиваля ещё не открыт."); return; }
        if (ActiveFestival == FestivalType.None) { AddLog("Фестивальные грядки продаются только во время фестиваля."); return; }
        if (_purchasedFestivalBedTypes.Contains(ActiveFestival)) { AddLog($"Грядка «{ActiveFestivalName}» уже куплена — по одной на каждый фестиваль за игру."); return; }

        decimal cost = FestivalBedCost[ActiveFestival];
        if (Currency < cost) { AddLog("Недостаточно монет для фестивальной грядки."); return; }

        Currency -= cost;
        var bed = new BedSlot(Beds.Count) { SpecialSeasonBed = ActiveFestival };
        Beds.Add(bed);
        _purchasedFestivalBedTypes.Add(ActiveFestival);
        FestivalBedsChanged?.Invoke();
        AddLog($"Куплена фестивальная грядка ({ActiveFestivalName}) за {Fmt.Money(cost)} монет.");
    }

    // ---------- Отладка ----------
    public void DebugAddMoney(decimal amount = 100000)
    {
        AddLog($"[Отладка] Выдано {Fmt.Money(amount)} монет.");
        Currency += amount;
    }

    public void DebugSetSeason(Season season)
    {
        var previousFestival = ActiveFestival;
        CurrentSeason = season;
        DayInSeason = 1;
        ActiveFestival = FestivalType.None;
        _ritualOrderIssuedThisFestival = false;

        if (previousFestival == FestivalType.FoodBattle) TrimFoodBattleOrders();
        ClearAllWeeds();
        RefreshOrders();
        AddLog($"[Отладка] Сезон принудительно установлен: {CurrentSeasonName}.");
    }

    public void DebugEnableFestival()
    {
        var festival = CurrentSeason switch
        {
            Season.Blossom => FestivalType.Balloons,
            Season.Heat => FestivalType.Solstice,
            Season.Decay => FestivalType.FoodBattle,
            Season.Frost => FestivalType.YearBirth,
            _ => FestivalType.None
        };
        _festivalsAllowed = true;
        ActiveFestival = festival;
        _ritualOrderIssuedThisFestival = false;
        ProcessFestivalDailyEffects(); // выпускает ритуальное объявление Солнцестояния и т.п. немедленно
        RefreshOrders();
        AddLog($"[Отладка] Включён фестиваль: {ActiveFestivalName}.");
    }

    public void DebugDisableFestival()
    {
        var previous = ActiveFestival;
        if (previous == FestivalType.None) { AddLog("[Отладка] Фестиваль и так не активен."); return; }

        ActiveFestival = FestivalType.None;
        _ritualOrderIssuedThisFestival = false;

        if (previous == FestivalType.FoodBattle) TrimFoodBattleOrders();
        if (previous == FestivalType.Solstice)
        {
            var ritual = Orders.Where(o => o.IsRitual).ToList();
            foreach (var o in ritual) Orders.Remove(o);
        }

        RefreshOrders();
        AddLog("[Отладка] Фестиваль выключен.");
    }

    private void AddLog(string message)
    {
        Log.Insert(0, $"[День {TotalDay}] {message}");
        while (Log.Count > 100) Log.RemoveAt(Log.Count - 1);
    }

    // ---------- Сохранение / загрузка ----------
    public GameSaveData CreateSave()
    {
        var data = new GameSaveData
        {
            Currency = Currency,
            TotalDay = TotalDay,
            DayInSeason = DayInSeason,
            CurrentSeason = CurrentSeason,
            Year = Year,
            AlchemyUnlocked = AlchemyUnlocked,
            AlchemyBookLevel = AlchemyBookLevel,
            FestivalShopUnlocked = FestivalShopUnlocked,
            PondUnlocked = PondUnlocked,
            PondUsedDay = PondUsedDay,
            AdvancedSeedsUnlocked = AdvancedSeedsUnlocked,
            ActiveFestival = ActiveFestival,
            NextUpgradeIndex = NextUpgradeIndex,
            StorageCapacity = StorageCapacity,
            MaxOrders = MaxOrders,
            FlatPriceBonus = _flatPriceBonus,
            HeatPermanentBonus = _heatPermanentBonus,
            WeedChanceReduction = _weedChanceReduction,
            BigDisinfectionUsed = _bigDisinfectionUsed,
            NoWeedsDaysLeft = _noWeedsDaysLeft,
            FestivalPotionActive = _festivalPotionActive,
            VictoryShown = _victoryShown,
            FestivalsAllowed = _festivalsAllowed,
            RitualOrderIssuedThisFestival = _ritualOrderIssuedThisFestival,
            PurchasedFestivalBedTypes = _purchasedFestivalBedTypes.ToList(),
            TotalPlaySeconds = PlayTime.TotalSeconds,
        };

        foreach (var b in _chanceBonuses) data.ChanceBonuses.Add(new ChanceBonusSaveData { Chance = b.Chance, Amount = b.Amount });
        foreach (var r in _pincodeRules) data.PincodeRules.Add(new PincodeRuleSaveData { Compare = r.Compare, Threshold = r.Threshold, Delta = r.Delta });

        foreach (var bed in Beds)
        {
            var bsd = new BedSaveData
            {
                Index = bed.Index,
                SpecialSeasonBed = bed.SpecialSeasonBed,
                PendingMessage = bed.PendingMessage,
                PoisonDays = new Dictionary<string, int>(bed.PoisonDays),
            };
            if (bed.Plant != null)
            {
                bsd.Plant = new PlantSaveData
                {
                    DefinitionName = bed.Plant.Definition.Name,
                    DaysGrown = bed.Plant.DaysGrown,
                    DaysSpoiling = bed.Plant.DaysSpoiling,
                    HarvestsDone = bed.Plant.HarvestsDone,
                    EffectiveGrowthDays = bed.Plant.EffectiveGrowthDays,
                    EffectiveSpoilDays = bed.Plant.EffectiveSpoilDays,
                    LastFertilizedDay = bed.Plant.LastFertilizedDay,
                    HasMatured = bed.Plant.IsMature,
                };
            }
            if (bed.Weed != null)
            {
                bsd.Weed = new WeedSaveData
                {
                    DefinitionName = bed.Weed.Definition.Name,
                    HandDaysDone = bed.Weed.HandDaysDone,
                    LastHandClearDay = bed.Weed.LastHandClearDay,
                };
            }
            data.Beds.Add(bsd);
        }

        foreach (var item in Storage)
            data.Storage.Add(new HarvestedSaveData { PlantName = item.PlantName, Price = item.Price, IsRot = item.IsRot, IsAlchemyItem = item.IsAlchemyItem });

        foreach (var order in Orders)
            data.Orders.Add(new OrderSaveData
            {
                PlantName = order.PlantName,
                Quantity = order.Quantity,
                Reward = order.Reward,
                IsRitual = order.IsRitual,
                IsFoodBattleBonus = order.IsFoodBattleBonus,
                ExtraItemName = order.ExtraItemName,
                DayCreated = order.DayCreated,
                MultiRequirements = order.MultiRequirements,
            });

        foreach (var stock in SeedStocks)
            data.SeedStocks.Add(new SeedSaveData { DefinitionName = stock.Definition.Name, Count = stock.Count });

        foreach (var def in UnlockedPlantDefs)
            data.UnlockedPlantNames.Add(def.Name);

        foreach (var c in Consumables)
            data.Consumables.Add(new ConsumableSaveData { Name = c.Name, Count = c.Count });

        return data;
    }

    public void LoadSave(GameSaveData data)
    {
        _victoryShown = true; // пока грузим — не показывать победное окно из-за смены суммы денег
        _priorPlayTime = TimeSpan.FromSeconds(data.TotalPlaySeconds);
        _sessionStartUtc = DateTime.UtcNow;

        Currency = data.Currency;
        TotalDay = data.TotalDay;
        DayInSeason = data.DayInSeason;
        CurrentSeason = data.CurrentSeason;
        Year = data.Year;
        AlchemyUnlocked = data.AlchemyUnlocked;
        AlchemyBookLevel = Math.Max(data.AlchemyBookLevel, data.AlchemyUnlocked ? 1 : 0);
        FestivalShopUnlocked = data.FestivalShopUnlocked;
        PondUnlocked = data.PondUnlocked;
        PondUsedDay = data.PondUsedDay;
        AdvancedSeedsUnlocked = data.AdvancedSeedsUnlocked;
        ActiveFestival = data.ActiveFestival;
        NextUpgradeIndex = data.NextUpgradeIndex;
        StorageCapacity = data.StorageCapacity;
        MaxOrders = data.MaxOrders;

        _flatPriceBonus = data.FlatPriceBonus;
        _heatPermanentBonus = data.HeatPermanentBonus;
        _weedChanceReduction = data.WeedChanceReduction;
        _bigDisinfectionUsed = data.BigDisinfectionUsed;
        _noWeedsDaysLeft = data.NoWeedsDaysLeft;
        _festivalPotionActive = data.FestivalPotionActive;
        _festivalsAllowed = data.FestivalsAllowed;
        _ritualOrderIssuedThisFestival = data.RitualOrderIssuedThisFestival;

        _chanceBonuses.Clear();
        foreach (var b in data.ChanceBonuses) _chanceBonuses.Add(new ChanceBonus(b.Chance, b.Amount));
        _pincodeRules.Clear();
        foreach (var r in data.PincodeRules) _pincodeRules.Add(new PincodeRule(r.Compare, r.Threshold, r.Delta));

        // Совместимость со старым форматом сохранений
        if (_pincodeRules.Count == 0 && data.GlobalPincodeAdjust != 0)
            _pincodeRules.Add(new PincodeRule(PincodeCompare.Always, 0, data.GlobalPincodeAdjust));
        if (_chanceBonuses.Count == 0 && data.PriceBonusChance > 0 && data.PriceBonusAmount > 0)
            _chanceBonuses.Add(new ChanceBonus(Math.Min(1.0, data.PriceBonusChance), data.PriceBonusAmount));

        _purchasedFestivalBedTypes.Clear();
        foreach (var t in data.PurchasedFestivalBedTypes) _purchasedFestivalBedTypes.Add(t);
        Raise(nameof(NextUpgrade));
        Raise(PotionStateChanged);
        FestivalBedsChanged?.Invoke();

        Beds.Clear();
        foreach (var bsd in data.Beds)
        {
            var bed = new BedSlot(bsd.Index) { SpecialSeasonBed = bsd.SpecialSeasonBed, PendingMessage = bsd.PendingMessage };
            foreach (var kv in bsd.PoisonDays) bed.PoisonDays[kv.Key] = kv.Value;
            if (bsd.PoisonProtectionDaysLeft > 0 && !bed.PoisonDays.ContainsKey("Базовая отрава"))
                bed.PoisonDays["Базовая отрава"] = bsd.PoisonProtectionDaysLeft;

            if (bsd.Plant != null)
            {
                var def = GameData.FindPlant(bsd.Plant.DefinitionName);
                if (def != null)
                {
                    bed.Plant = new PlantInstance(def, bsd.Plant.EffectiveGrowthDays, bsd.Plant.EffectiveSpoilDays)
                    {
                        DaysGrown = bsd.Plant.DaysGrown,
                        DaysSpoiling = bsd.Plant.DaysSpoiling,
                        HarvestsDone = bsd.Plant.HarvestsDone,
                        LastFertilizedDay = bsd.Plant.LastFertilizedDay,
                        HasMatured = bsd.Plant.HasMatured,
                    };
                }
            }
            if (bsd.Weed != null)
            {
                var wdef = GameData.FindWeed(bsd.Weed.DefinitionName);
                if (wdef != null)
                {
                    bed.Weed = new WeedInstance(wdef)
                    {
                        HandDaysDone = bsd.Weed.HandDaysDone,
                        LastHandClearDay = bsd.Weed.LastHandClearDay,
                    };
                }
            }
            Beds.Add(bed);
        }
        RecalculateNeighborEffects();

        Storage.Clear();
        foreach (var s in data.Storage)
            Storage.Add(new HarvestedItem { PlantName = s.PlantName, Price = s.Price, IsRot = s.IsRot, IsAlchemyItem = s.IsAlchemyItem });

        Orders.Clear();
        foreach (var o in data.Orders)
            Orders.Add(new MarketOrder
            {
                PlantName = o.PlantName,
                Quantity = o.Quantity,
                Reward = o.Reward,
                IsRitual = o.IsRitual,
                IsFoodBattleBonus = o.IsFoodBattleBonus,
                ExtraItemName = o.ExtraItemName ?? (o.RequiresWaffleSet ? "Вафельный набор" : null),
                DayCreated = o.DayCreated,
                MultiRequirements = o.MultiRequirements,
            });

        SeedStocks.Clear();
        foreach (var s in data.SeedStocks)
        {
            var def = GameData.FindPlant(s.DefinitionName);
            if (def != null) SeedStocks.Add(new SeedStock(def, s.Count));
        }

        UnlockedPlantDefs.Clear();
        foreach (var name in data.UnlockedPlantNames)
        {
            var def = GameData.FindPlant(name);
            if (def != null) UnlockedPlantDefs.Add(def);
        }

        Consumables.Clear();
        foreach (var c in data.Consumables)
            Consumables.Add(new ConsumableStock { Name = c.Name, Count = c.Count });

        _victoryShown = data.VictoryShown;

        Log.Clear();
        AddLog("Игра загружена из файла.");
    }

    public void SaveToFile(string path)
    {
        var data = CreateSave();
        SaveRepository.Save(path, data);
    }

    public void LoadFromFile(string path)
    {
        var data = SaveRepository.Load(path);
        if (data != null) LoadSave(data);
    }
}
