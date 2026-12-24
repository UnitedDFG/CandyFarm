using System.Windows;
using System.Windows.Input;

namespace CandyFarm.Views;

// Только поведение окна: закрыть с результатом и перетаскивание. Тексты берутся из DataContext
public partial class GameDialog : Window
{
    public GameDialog()
    {
        InitializeComponent();
    }

    private void Yes_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void No_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
