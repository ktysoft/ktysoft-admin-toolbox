using System.Windows.Controls;

namespace KTYSoft.AdminTools.Views;

public partial class CommandLibraryView : UserControl
{
    public CommandLibraryView()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is ViewModels.CommandLibraryViewModel vm)
        {
            vm.RefreshHistory();
        }
    }
}