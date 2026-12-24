using System.Windows;
using CandyFarm.Services;
using CandyFarm.ViewModels;
using Microsoft.Win32;

namespace CandyFarm.Views;

// Настоящие окна для IDialogService
public class WpfDialogService : IDialogService
{
    private const string DbFilter = "База данных SQLite Candy Farm (*.db)|*.db|Все файлы|*.*";

    private static Window? Owner => Application.Current?.MainWindow;

    public bool AskYesNo(string title, string message, string yesText = "Да", string noText = "Нет")
    {
        var dialog = CreateDialog(new DialogViewModel(title, message, yesText, noText));
        return dialog.ShowDialog() == true;
    }

    public void ShowInfo(string title, string message)
    {
        CreateDialog(new DialogViewModel(title, message, "OK", null)).ShowDialog();
    }

    // Показывает окно чуть позже, когда закончится текущее действие игрока
    public void ShowInfoLater(string title, string message)
    {
        Application.Current?.Dispatcher.BeginInvoke(new System.Action(() => ShowInfo(title, message)));
    }

    public string? AskSavePath()
    {
        var dialog = new SaveFileDialog { Filter = DbFilter, FileName = "save.db" };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public string? AskOpenPath()
    {
        var dialog = new OpenFileDialog { Filter = DbFilter };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public void ShowResults(ResultsViewModel results)
    {
        new ResultsWindow { DataContext = results, Owner = Owner }.Show();
    }

    public void ShowReference(ReferenceViewModel reference)
    {
        new ReferenceWindow { DataContext = reference, Owner = Owner }.Show();
    }

    private static GameDialog CreateDialog(DialogViewModel viewModel)
    {
        var dialog = new GameDialog { DataContext = viewModel };
        var owner = Owner;
        if (owner != null && owner.IsLoaded)
        {
            dialog.Owner = owner;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
        return dialog;
    }
}
