using System.Windows;
using CandyFarm.Services;
using CandyFarm.ViewModels;
using CandyFarm.Views;

namespace CandyFarm;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // ViewModel создаём здесь и отдаём окну как DataContext
        MainViewModel viewModel = new MainViewModel(new WpfDialogService());
        MainWindow window = new MainWindow();
        window.DataContext = viewModel;
        window.Show();
    }
}
