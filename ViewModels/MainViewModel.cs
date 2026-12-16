using System.Collections.ObjectModel;
using CandyFarm.Models;
using CandyFarm.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CandyFarm.ViewModels;

public class MainViewModel : ObservableObject
{
    private const int DaysInSeason = 20;
    private const int MaxOrders = 3;
    private const int SeedsInPack = 5;
    private const int FestivalChance = 20;
    private const int MaxLog = 30;

    private readonly IDialogService _dialog;

    private int _day = 1;
    private int _money;
    private int _storageCapacity = 5;
    private string _message = "";
    private Season _season = Season.Blossom;
    private bool _isFestival;

    public Random Random { get; set; } = new Random();

    // В тестах сорняки можно выключить, чтобы они не появлялись случайно
    public bool WeedsEnabled { get; set; } = true;

    public ObservableCollection<BedViewModel> Beds { get; } = new ObservableCollection<BedViewModel>();
    public ObservableCollection<HarvestedItem> Storage { get; } = new ObservableCollection<HarvestedItem>();
    public ObservableCollection<Order> Orders { get; } = new ObservableCollection<Order>();
    public ObservableCollection<SeedStock> SeedStocks { get; } = new ObservableCollection<SeedStock>();
    public ObservableCollection<Upgrade> Upgrades { get; } = new ObservableCollection<Upgrade>();
    public ObservableCollection<string> Log { get; } = new ObservableCollection<string>();
    public List<Recipe> Recipes { get; } = GameData.Recipes;

    // На сколько цифр улучшения сократили пинкод
    public int CodeReduction { get; private set; }

    public int Day
    {
        get { return _day; }
        set { SetProperty(ref _day, value); }
    }

    public int Money
    {
        get { return _money; }
        set { SetProperty(ref _money, value); }
    }

    public int StorageCapacity
    {
        get { return _storageCapacity; }
        set
        {
            SetProperty(ref _storageCapacity, value);
            OnPropertyChanged(nameof(StorageTitle));
        }
    }

    public string StorageTitle
    {
        get { return "Склад (" + Storage.Count + "/" + StorageCapacity + ")"; }
    }

    public string Message
    {
        get { return _message; }
        set
        {
            SetProperty(ref _message, value);
            if (value != "") AddLog(value);
        }
    }

    public Season CurrentSeason
    {
        get { return _season; }
        set
        {
            SetProperty(ref _season, value);
            OnPropertyChanged(nameof(SeasonName));
        }
    }

    // Фестиваль: на весь сезон семена в магазине вдвое дешевле
    public bool IsFestival
    {
        get { return _isFestival; }
        set
        {
            SetProperty(ref _isFestival, value);
            OnPropertyChanged(nameof(FestivalText));
            UpdateSeedPrices();
        }
    }

    public string FestivalText
    {
        get { return _isFestival ? "Фестиваль! Семена со скидкой 50%" : ""; }
    }

    public string SeasonName
    {
        get
        {
            if (CurrentSeason == Season.Blossom) return "Цветение";
            if (CurrentSeason == Season.Heat) return "Жара";
            if (CurrentSeason == Season.Decay) return "Увядание";
            return "Холод";
        }
    }

    public RelayCommand NextDayCommand { get; }
    public RelayCommand<HarvestedItem> SellCommand { get; }
    public RelayCommand<Order> FulfillOrderCommand { get; }
    public RelayCommand<PlantDefinition> BuySeedsCommand { get; }
    public RelayCommand<Upgrade> BuyUpgradeCommand { get; }
    public RelayCommand<Recipe> CraftCommand { get; }

    public MainViewModel(IDialogService dialog)
    {
        _dialog = dialog;

        NextDayCommand = new RelayCommand(NextDay);
        SellCommand = new RelayCommand<HarvestedItem>(Sell);
        FulfillOrderCommand = new RelayCommand<Order>(FulfillOrder);
        BuySeedsCommand = new RelayCommand<PlantDefinition>(BuySeeds);
        BuyUpgradeCommand = new RelayCommand<Upgrade>(BuyUpgrade);
        CraftCommand = new RelayCommand<Recipe>(Craft);

        for (int i = 1; i <= 4; i++)
        {
            Beds.Add(new BedViewModel(this, i));
        }

        // для каждого растения заводим запись о семенах, на старте есть 5 семян вишни
        foreach (PlantDefinition plant in GameData.Plants)
        {
            SeedStocks.Add(new SeedStock(plant, 0));
        }
        SeedStocks[0].Count = 5;

        Upgrades.Add(new Upgrade("Склад +5 мест", 30, UpgradeKind.BiggerStorage));
        Upgrades.Add(new Upgrade("Новая грядка", 60, UpgradeKind.NewBed));
        Upgrades.Add(new Upgrade("Пинкод короче на 1 цифру", 80, UpgradeKind.ShortCode));

        RefreshOrders();
    }

    private void NextDay()
    {
        Day++;
        Message = "";

        foreach (BedViewModel bed in Beds)
        {
            bed.NextDay();
        }

        // каждые 20 дней сезон меняется на следующий
        Season oldSeason = CurrentSeason;
        int seasonNumber = ((Day - 1) / DaysInSeason) % 4;
        CurrentSeason = (Season)seasonNumber;

        // при смене сезона бывает фестиваль, предыдущий заканчивается
        if (CurrentSeason != oldSeason)
        {
            IsFestival = Random.Next(100) < FestivalChance;
            if (IsFestival) Message = "Начался фестиваль сезона: " + SeasonName;
        }

        AddLog("Наступил день " + Day + " (" + SeasonName + ")");

        SpawnWeeds();
        RecalculateEffects();
        RefreshOrders();
    }

    // ---------- сорняки и соседи ----------

    private void SpawnWeeds()
    {
        if (!WeedsEnabled) return;

        foreach (BedViewModel bed in Beds)
        {
            if (bed.Weed != null) continue;

            foreach (WeedDefinition definition in GameData.Weeds)
            {
                if (Random.Next(100) < definition.ChancePercent)
                {
                    bed.Weed = new Weed(definition);
                    Message = "На грядке " + bed.Number + " вырос сорняк: " + definition.Name;
                    break;
                }
            }
        }
    }

    // Пересчитывает влияние соседей и сорняков на все растения
    public void RecalculateEffects()
    {
        // сорняк Пыльник ускоряет порчу всех растений на всех грядках
        int allPenalty = 0;
        foreach (BedViewModel bed in Beds)
        {
            if (bed.Weed != null) allPenalty += bed.Weed.Definition.AllSpoilPenalty;
        }

        for (int i = 0; i < Beds.Count; i++)
        {
            Plant? plant = Beds[i].Plant;
            if (plant == null) continue;

            Plant? left = i > 0 ? Beds[i - 1].Plant : null;
            Plant? right = i < Beds.Count - 1 ? Beds[i + 1].Plant : null;

            // фруктовые: если оба соседа тоже фруктовые, рост короче
            plant.NeighborGrowthReduction = 0;
            if (plant.Definition.Class == PlantClass.Fruit && IsClass(left, PlantClass.Fruit) && IsClass(right, PlantClass.Fruit))
            {
                plant.NeighborGrowthReduction = plant.Definition.ClassValue;
            }

            // цветы рядом удлиняют срок порчи фруктовых и овощных
            plant.NeighborSpoilBonus = 0;
            if (plant.Definition.Class == PlantClass.Fruit || plant.Definition.Class == PlantClass.Vegetable)
            {
                plant.NeighborSpoilBonus = FlowerBonus(left) + FlowerBonus(right);
            }

            plant.SpoilPenalty = allPenalty;
            if (Beds[i].Weed != null) plant.SpoilPenalty += Beds[i].Weed!.Definition.SelfSpoilPenalty;
        }

        foreach (BedViewModel bed in Beds)
        {
            bed.Refresh();
        }
    }

    private static bool IsClass(Plant? plant, PlantClass plantClass)
    {
        return plant != null && plant.Definition.Class == plantClass;
    }

    private static int FlowerBonus(Plant? neighbor)
    {
        if (neighbor != null && neighbor.Definition.Class == PlantClass.Flower)
        {
            return neighbor.Definition.ClassValue;
        }
        return 0;
    }

    // ---------- семена ----------

    public int GetSeedCount(PlantDefinition plant)
    {
        foreach (SeedStock stock in SeedStocks)
        {
            if (stock.Plant == plant) return stock.Count;
        }
        return 0;
    }

    public void UseSeed(PlantDefinition plant)
    {
        foreach (SeedStock stock in SeedStocks)
        {
            if (stock.Plant == plant) stock.Count--;
        }
    }

    private int GetSeedPrice(PlantDefinition plant)
    {
        if (!IsFestival) return plant.SeedPrice;
        return Math.Max(1, plant.SeedPrice / 2);
    }

    private void UpdateSeedPrices()
    {
        foreach (SeedStock stock in SeedStocks)
        {
            stock.Price = GetSeedPrice(stock.Plant);
        }
    }

    private void BuySeeds(PlantDefinition? plant)
    {
        if (plant == null) return;

        if (Money < GetSeedPrice(plant))
        {
            Message = "Не хватает монет на семена";
            return;
        }

        int price = GetSeedPrice(plant);
        Money -= price;
        foreach (SeedStock stock in SeedStocks)
        {
            if (stock.Plant == plant) stock.Count += SeedsInPack;
        }
        Message = "Куплено " + SeedsInPack + " семян: " + plant.Name;
    }

    // ---------- склад ----------

    // Кладёт урожай на склад. Если склад полон, спрашивает игрока: выбросить самый старый предмет или новый
    public bool AddToStorage(HarvestedItem item)
    {
        if (Storage.Count >= StorageCapacity)
        {
            string oldName = Storage[0].DisplayName;
            bool keepNew = _dialog.Ask("Склад переполнен",
                "Склад полон! Оставить новый урожай «" + item.DisplayName + "»?\n\n" +
                "Да — оставить новый, самый старый предмет «" + oldName + "» будет выброшен.\n" +
                "Нет — выбросить новый урожай.");

            if (!keepNew)
            {
                Message = "Новый урожай выброшен";
                return false;
            }
            Storage.RemoveAt(0);
        }

        Storage.Add(item);
        OnPropertyChanged(nameof(StorageTitle));
        return true;
    }

    private void Sell(HarvestedItem? item)
    {
        if (item == null) return;

        Money += item.Price;
        Storage.Remove(item);
        OnPropertyChanged(nameof(StorageTitle));
        Message = "Продано: " + item.DisplayName + " за " + item.Price;
    }

    // ---------- доска заказов ----------

    private void RefreshOrders()
    {
        while (Orders.Count < MaxOrders)
        {
            PlantDefinition plant = GameData.Plants[Random.Next(GameData.Plants.Count)];
            int quantity = Random.Next(1, 4);

            Orders.Add(new Order
            {
                PlantName = plant.Name,
                Quantity = quantity,
                Reward = quantity * plant.BasePrice * 2
            });
        }
    }

    private void FulfillOrder(Order? order)
    {
        if (order == null) return;

        // гниль для заказа не подходит
        List<HarvestedItem> suitable = new List<HarvestedItem>();
        foreach (HarvestedItem item in Storage)
        {
            if (!item.IsRot && item.PlantName == order.PlantName) suitable.Add(item);
        }

        if (suitable.Count < order.Quantity)
        {
            Message = "Не хватает на складе: " + order.PlantName;
            return;
        }

        for (int i = 0; i < order.Quantity; i++)
        {
            Storage.Remove(suitable[i]);
        }

        Money += order.Reward;
        Orders.Remove(order);
        OnPropertyChanged(nameof(StorageTitle));
        Message = "Заказ выполнен, награда: " + order.Reward;
    }

    // ---------- улучшения ----------

    private void BuyUpgrade(Upgrade? upgrade)
    {
        if (upgrade == null || upgrade.IsBought) return;

        if (Money < upgrade.Price)
        {
            Message = "Не хватает монет на улучшение";
            return;
        }

        Money -= upgrade.Price;
        upgrade.IsBought = true;

        if (upgrade.Kind == UpgradeKind.BiggerStorage)
        {
            StorageCapacity += 5;
        }
        else if (upgrade.Kind == UpgradeKind.NewBed)
        {
            Beds.Add(new BedViewModel(this, Beds.Count + 1));
            RecalculateEffects();
        }
        else if (upgrade.Kind == UpgradeKind.ShortCode)
        {
            CodeReduction++;
        }

        Message = "Куплено улучшение: " + upgrade.Name;
    }

    // ---------- алхимия ----------

    private void Craft(Recipe? recipe)
    {
        if (recipe == null) return;

        // проверяем, что всё нужное есть на складе (гниль не подходит)
        foreach (RecipeIngredient ingredient in recipe.Ingredients)
        {
            if (CountGood(ingredient.PlantName) < ingredient.Count)
            {
                Message = "Не хватает ингредиентов: " + ingredient.PlantName;
                return;
            }
        }

        foreach (RecipeIngredient ingredient in recipe.Ingredients)
        {
            RemoveFromStorage(ingredient.PlantName, ingredient.Count);
        }

        Storage.Add(new HarvestedItem { PlantName = recipe.Name, Price = recipe.Price });
        OnPropertyChanged(nameof(StorageTitle));
        Message = "Сварено: " + recipe.Name;
    }

    private int CountGood(string plantName)
    {
        int count = 0;
        foreach (HarvestedItem item in Storage)
        {
            if (!item.IsRot && item.PlantName == plantName) count++;
        }
        return count;
    }

    private void RemoveFromStorage(string plantName, int count)
    {
        for (int i = 0; i < count; i++)
        {
            foreach (HarvestedItem item in Storage)
            {
                if (!item.IsRot && item.PlantName == plantName)
                {
                    Storage.Remove(item);
                    break;
                }
            }
        }
    }

    // ---------- журнал ----------

    private void AddLog(string text)
    {
        Log.Insert(0, "День " + Day + ": " + text);
        if (Log.Count > MaxLog) Log.RemoveAt(Log.Count - 1);
    }
}
