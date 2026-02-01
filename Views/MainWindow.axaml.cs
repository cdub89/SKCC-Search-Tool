using Avalonia.Controls;
using Avalonia.Interactivity;

namespace SKCC_LookUp_Tool.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void AboutButton_Click(object? sender, RoutedEventArgs e)
    {
        var aboutWindow = new AboutWindow
        {
            Icon = this.Icon
        };
        aboutWindow.ShowDialog(this);
    }
}
