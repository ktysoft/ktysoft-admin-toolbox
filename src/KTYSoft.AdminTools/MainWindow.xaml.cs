using System.Windows;
using KTYSoft.AdminTools.ViewModels;

namespace KTYSoft.AdminTools;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
        Loaded += (_, _) => NavList.SelectedIndex = 0;
        StateChanged += (_, _) => UpdateMaxRestoreGlyph();
        UpdateMaxRestoreGlyph();
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void OnMaxRestoreClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void UpdateMaxRestoreGlyph()
    {
        // Büyütülmüşken "geri yükle", normalde "büyüt" simgesi göster.
        MaxRestoreGlyph.Text = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
    }
}