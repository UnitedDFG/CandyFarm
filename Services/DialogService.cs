using System.Windows;

namespace CandyFarm.Services;

public class DialogService : IDialogService
{
    public bool Ask(string title, string text)
    {
        MessageBoxResult result = MessageBox.Show(text, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        return result == MessageBoxResult.Yes;
    }
}
