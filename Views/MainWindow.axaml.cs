using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using SKCC_Search_Tool.ViewModels;

namespace SKCC_Search_Tool.Views;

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
