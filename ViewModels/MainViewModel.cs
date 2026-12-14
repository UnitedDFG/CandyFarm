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

    private readonly IDialogService _dialog;
    private readonly Random _random = new Random();

    private int _day = 1;
    private int _money = 20;
    private int _storageCapacity = 5;
    private string _message = "";
    private Season _season = Season.Blossom;

    public List<BedViewModel> Beds { get; } = new List<BedViewModel>();
    public ObservableCollection<HarvestedItem> Storage { get; } = new ObservableCollection<HarvestedItem>();
    public ObservableCollection<Order> Orders { get; } = new ObservableCollection<Order>();
    public ObservableCollection<SeedStock> SeedStocks { get; } = new ObservableCollection<SeedStock>();
    public List<PlantDefinition> Plants { get; } = GameData.Plants;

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
        set { SetProperty(ref _message, value); }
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

    public MainViewModel(IDialogService dialog)
    {
        _dialog = dialog;

        NextDayCommand = new RelayCommand(NextDay);
        SellCommand = new RelayCommand<HarvestedItem>(Sell);
        FulfillOrderCommand = new RelayCommand<Order>(FulfillOrder);
        BuySeedsCommand = new RelayCommand<PlantDefinition>(BuySeeds);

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
        int seasonNumber = ((Day - 1) / DaysInSeason) % 4;
        CurrentSeason = (Season)seasonNumber;

        RefreshOrders();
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

    private void BuySeeds(PlantDefinition? plant)
    {
        if (plant == null) return;

        if (Money < plant.SeedPrice)
        {
            Message = "Не хватает монет на семена";
            return;
        }

        Money -= plant.SeedPrice;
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
            PlantDefinition plant = GameData.Plants[_random.Next(GameData.Plants.Count)];
            int quantity = _random.Next(1, 4);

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
}
