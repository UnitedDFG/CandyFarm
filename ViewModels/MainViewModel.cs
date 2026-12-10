using CandyFarm.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CandyFarm.ViewModels;

public class MainViewModel : ObservableObject
{
    private const int DaysInSeason = 20;

    private int _day = 1;
    private int _money = 20;
    private Season _season = Season.Blossom;

    public List<BedViewModel> Beds { get; } = new List<BedViewModel>();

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

    public MainViewModel()
    {
        NextDayCommand = new RelayCommand(NextDay);

        for (int i = 1; i <= 4; i++)
        {
            Beds.Add(new BedViewModel(this, i));
        }
    }

    private void NextDay()
    {
        Day++;

        foreach (BedViewModel bed in Beds)
        {
            bed.NextDay();
        }

        // каждые 20 дней сезон меняется на следующий
        int seasonNumber = ((Day - 1) / DaysInSeason) % 4;
        CurrentSeason = (Season)seasonNumber;
    }
}
