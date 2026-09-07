using System.Windows.Controls;

namespace KTYSoft.AdminTools.Views;

public partial class StorageManagerView : UserControl
{
    public StorageManagerView()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is ViewModels.StorageManagerViewModel vm)
        {
            vm.RefreshData();
        }
    }
}