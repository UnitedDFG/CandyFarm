using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Threading;
using CandyFarm.Views.Controls;
using CandyFarm.ViewModels;
using Xunit;

namespace CandyFarm.Tests;

// Кнопка нажимается по-настоящему: создаём контрол, находим Button и вызываем её клик
public class ButtonClickTests
{
    private static readonly object AppLock = new();

    // WPF-элементы создаются только в потоке STA
    private static void RunInStaThread(Action test)
    {
        Exception? error = null;

        var thread = new Thread(() =>
        {
            try
            {
                lock (AppLock)
                {
                    if (Application.Current == null)
                    {
                        var app = new App();
                        app.InitializeComponent();
                    }
                }

                test();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (error != null)
            throw error;
    }

    private static StatusBarControl CreateMountedStatusBar(MainViewModel game)
    {
        var statusBar = new StatusBarControl { DataContext = game };
        var host = new Window
        {
            Content = statusBar,
            Width = 800,
            Height = 100,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            ShowActivated = false,
            Left = -10000,
            Top = -10000
        };
        host.Show();
        host.UpdateLayout();
        return statusBar;
    }

    private static Button? FindButton(DependencyObject parent, string text)
    {
        foreach (object child in LogicalTreeHelper.GetChildren(parent))
        {
            if (child is Button button && button.Content?.ToString() == text)
                return button;

            if (child is DependencyObject inner)
            {
                var found = FindButton(inner, text);
                if (found != null)
                    return found;
            }
        }
        return null;
    }

    private static void Click(Button button)
    {
        var peer = new ButtonAutomationPeer(button);
        var invoke = (IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!;
        invoke.Invoke();

        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(
            DispatcherPriority.Background,
            new DispatcherOperationCallback(_ =>
            {
                frame.Continue = false;
                return null;
            }), null);
        Dispatcher.PushFrame(frame);
    }

    [Fact]
    public void ClickOnSleepButton_ChangesDay()
    {
        RunInStaThread(() =>
        {
            var game = new MainViewModel();
            var statusBar = CreateMountedStatusBar(game);

            var button = FindButton(statusBar, "Спать (новый день)");
            Assert.NotNull(button);
            Click(button!);

            Assert.Equal(2, game.TotalDay);
        });
    }

    [Fact]
    public void ClickOnSleepButton_20Times_ChangesSeason()
    {
        RunInStaThread(() =>
        {
            var game = new MainViewModel();
            var statusBar = CreateMountedStatusBar(game);
            var button = FindButton(statusBar, "Спать (новый день)")!;

            for (int i = 0; i < 20; i++)
                Click(button);

            Assert.Equal(Models.Season.Heat, game.CurrentSeason);
        });
    }
}