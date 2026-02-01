using Avalonia.Controls;
using Avalonia.Interactivity;
using SKCC_LookUp_Tool.ViewModels;

namespace SKCC_LookUp_Tool.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        DataContext = new AboutViewModel();
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
