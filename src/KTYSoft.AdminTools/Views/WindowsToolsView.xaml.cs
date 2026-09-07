using System.Windows.Controls;

namespace KTYSoft.AdminTools.Views;

public partial class WindowsToolsView : UserControl
{
    public WindowsToolsView()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is ViewModels.WindowsToolsViewModel vm)
        {
            vm.Initialize();
        }
    }
}