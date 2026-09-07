using System.Diagnostics;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

/// <summary>
/// Hakkımızda sayfası: program özeti, geliştirici, sürüm ve lisans bilgileri.
/// </summary>
public sealed class AboutViewModel : ObservableObject
{
    private const string WebsiteUrl = "https://ktysoft.com.tr";
    private const string EmailAddress = "info@ktysoft.com.tr";

    public AboutViewModel()
    {
        OpenWebsiteCommand = new RelayCommand(_ => OpenWebsite());
        SendEmailCommand = new RelayCommand(_ => SendEmail());
    }

    public RelayCommand OpenWebsiteCommand { get; }
    public RelayCommand SendEmailCommand { get; }

    public string AppVersion { get; } = MainViewModel.GetAppVersion();

    public string Website => "ktysoft.com.tr";
    public string Email => EmailAddress;

    private Uri? _browserSource;
    /// <summary>Site uygulama içindeki gömülü tarayıcıda açılır (harici pencere yok).</summary>
    public Uri? BrowserSource
    {
        get => _browserSource;
        private set => SetProperty(ref _browserSource, value);
    }

    /// <summary>Site yalnızca uygulama içindeki gömülü tarayıcıda açılır (harici pencere yok).</summary>
    public void OpenWebsite()
    {
        try
        {
            var uri = new Uri(WebsiteUrl, UriKind.Absolute);
            if (_browserSource != null && _browserSource.Equals(uri))
            {
                // Aynı URL'ye tekrar tıklanırsa SetProperty değişiklik algılamaz;
                // gömülü tarayıcının yeniden gezinmesi için olayı zorla tetikle.
                OnPropertyChanged(nameof(BrowserSource));
                return;
            }

            BrowserSource = uri;
        }
        catch (Exception ex)
        {
            App.Logger?.Warning($"Web sitesi açılamadı — {ex.Message}");
        }
    }

    private static void SendEmail()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = $"mailto:{EmailAddress}",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            App.Logger?.Warning($"E-posta uygulaması açılamadı — {ex.Message}");
        }
    }
}
