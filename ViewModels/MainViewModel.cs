using CandyFarm.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CandyFarm.ViewModels;

public class MainViewModel : ObservableObject
{
    private const int DaysInSeason = 20;

    private int _day = 1;
    private Season _season = Season.Blossom;

    public int Day
    {
        get => _day;
        set => SetProperty(ref _day, value);
    }

    public Season CurrentSeason
    {
        get => _season;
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
    }

    private void NextDay()
    {
        Day++;

        // каждые 20 дней сезон меняется на следующий
        int seasonNumber = ((Day - 1) / DaysInSeason) % 4;
        CurrentSeason = (Season)seasonNumber;
    }
}
