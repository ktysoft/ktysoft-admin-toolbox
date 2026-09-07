using System.Windows.Controls;

namespace KTYSoft.AdminTools.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        // Sistem özeti görünüm ilk açıldığında otomatik yüklenir; sonraki açılışlarda önbellek kullanılır.
        if (DataContext is ViewModels.DashboardViewModel vm)
        {
            await vm.LoadAsync();
        }
    }
}
