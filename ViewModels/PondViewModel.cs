using System.ComponentModel;
using System.Windows.Input;

namespace CandyFarm.ViewModels;

public class PondViewModel : ViewModelBase
{
    private readonly MainViewModel _game;

    public ICommand TakeBottleCommand { get; }

    public PondViewModel(MainViewModel game)
    {
        _game = game;
        TakeBottleCommand = new RelayCommand(_ => _game.TakeWaterBottle(), _ => _game.PondAvailable);
        _game.PropertyChanged += Game_PropertyChanged;
    }

    private void Game_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.PondUnlocked) or nameof(MainViewModel.PondAvailable)
            or nameof(MainViewModel.TotalDay))
        {
            Raise(nameof(IsVisible));
            Raise(nameof(ButtonText));
            Raise(nameof(StatusText));
        }
    }

    public bool IsVisible => _game.PondUnlocked;

    public string ButtonText => _game.PondAvailable ? "💧 Пруд" : "💧 Пруд (сегодня использован)";

    public string StatusText => _game.PondAvailable
        ? "Сегодня пруд ещё не использован. Можно набрать бутылку воды (продаётся за 1, нужна для рецептов) "
          + "ИЛИ полить одно растение кнопкой на его грядке (−1 день роста)."
        : "Сегодня пруд уже использован — приходите завтра.";
}
