using System.Windows.Controls;

namespace KTYSoft.AdminTools.Views;

public partial class UsersGroupsView : UserControl
{
    public UsersGroupsView()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is ViewModels.UsersGroupsViewModel vm)
        {
            vm.RefreshAll();
        }
    }
}