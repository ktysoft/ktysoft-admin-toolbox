using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace KTYSoft.AdminTools.Views;

public partial class AboutView : UserControl
{
    private ViewModels.AboutViewModel? _vm;

    public AboutView()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is ViewModels.AboutViewModel vm && !ReferenceEquals(_vm, vm))
        {
            if (_vm != null)
            {
                _vm.PropertyChanged -= OnVmChanged;
            }

            _vm = vm;
            _vm.PropertyChanged += OnVmChanged;
        }

        // Kenar çubuğundan siteye tıklanıp sonra bu görünüme gelinirse
        // BrowserSource önceden doludur; gömülü tarayıcıda hemen göster.
        if (_vm?.BrowserSource != null)
        {
            _ = NavigateAsync(_vm.BrowserSource);
        }
    }

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModels.AboutViewModel.BrowserSource)
            && _vm?.BrowserSource != null)
        {
            _ = NavigateAsync(_vm.BrowserSource);
        }
    }

    /// <summary>
    /// WebView2 Source özelliğine null atanamaz (NotImplementedException verir);
    /// bu yüzden gezinme yalnızca gerçek bir adres geldiğinde kod tarafından yapılır.
    /// WebView2 çalışma ortamı yoksa bilgi metni gösterilir.
    /// </summary>
    private async Task NavigateAsync(Uri uri)
    {
        try
        {
            await Browser.EnsureCoreWebView2Async();
            Browser.Source = uri;
        }
        catch (Exception ex)
        {
            Browser.Visibility = Visibility.Collapsed;
            BrowserFallback.Visibility = Visibility.Visible;
            App.Logger?.Warning($"Gömülü tarayıcı başlatılamadı — {ex.Message}");
        }
    }
}
