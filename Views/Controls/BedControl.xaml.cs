using System.Windows;
using System.Windows.Controls;

namespace CandyFarm.Views.Controls;

public partial class BedControl : UserControl
{
    // Название грядки задаётся в MainWindow.xaml: <controls:BedControl Title="Грядка 1"/>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register("Title", typeof(string), typeof(BedControl), new PropertyMetadata(""));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public BedControl()
    {
        InitializeComponent();
    }
}
