using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KTYSoft.AdminTools.ViewModels;

namespace KTYSoft.AdminTools;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
        PreviewKeyDown += OnWindowKeyDown;
        Deactivated += (_, _) => ClearSearch();
        StateChanged += (_, _) => UpdateMaxRestoreGlyph();
        UpdateMaxRestoreGlyph();
    }

    private MainViewModel ViewModel => (MainViewModel)DataContext;

    private void ClearSearch() => ViewModel.GlobalSearchText = string.Empty;

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            GlobalSearch.Focus();
            GlobalSearch.SelectAll();
            e.Handled = true;
        }
    }

    /// <summary>Yazı odağı arama kutusunda kalır; oklar listede gezinir, Enter açar, Esc kapatır.</summary>
    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down or Key.Up when SearchList.Items.Count > 0:
                var step = e.Key == Key.Down ? 1 : -1;
                SearchList.SelectedIndex = Math.Clamp(SearchList.SelectedIndex + step, 0, SearchList.Items.Count - 1);
                SearchList.ScrollIntoView(SearchList.SelectedItem);
                break;
            case Key.Enter when SearchList.Items.Count > 0:
                ViewModel.OpenSearchResult((SearchResult)(SearchList.SelectedItem ?? SearchList.Items[0]));
                break;
            case Key.Escape:
                ClearSearch();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void OnSearchResultClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(SearchList, (DependencyObject)e.OriginalSource) is ListBoxItem { Content: SearchResult result })
        {
            ViewModel.OpenSearchResult(result);
        }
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
