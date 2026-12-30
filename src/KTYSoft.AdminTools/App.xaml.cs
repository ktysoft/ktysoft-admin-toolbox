using System.Globalization;
using System.IO;
using System.Windows;
using KTYSoft.AdminTools.Infrastructure;
using KTYSoft.AdminTools.Core.Data;
using KTYSoft.AdminTools.Core.Logging;
using KTYSoft.AdminTools.Core.Models;
using KTYSoft.AdminTools.Core.Settings;

namespace KTYSoft.AdminTools;

public partial class App : Application
{
    private static readonly string DataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "KTYSoft", "AdminTools");

    public static string AppDataDirectory => DataDirectory;

    public static AppLogger Logger { get; private set; } = null!;

    public static CommandLibrary Commands { get; } = new();

    public static UserStateService UserState { get; internal set; } = null!;

    public static SettingsService SettingsService { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        SubscribeToGlobalExceptions();

        // WPF bağlamaları varsayılan olarak en-US biçimi kullanır; sayılar Windows bölge ayarıyla gösterilir.
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        if (!Directory.Exists(DataDirectory))
        {
            Directory.CreateDirectory(DataDirectory);
        }

        Logger = new AppLogger(Path.Combine(DataDirectory, "logs"));

        if (e.Args.Contains("--smoke"))
        {
            var failures = RunSmokeTest();
            Shutdown(failures > 0 ? 1 : 0);
            return;
        }

        // Varsayılan dil: Türkçe
        LocalizationService.Instance.Culture = CultureInfo.GetCultureInfo("tr-TR");

        UserState = new UserStateService(DataDirectory);
        SettingsService = new SettingsService(DataDirectory);
        Logger.Information("Uygulama başlatıldı.");

        // Komut kütüphanesini yükle
        try
        {
            Commands.LoadEmbedded();
            Logger.Information($"Komut kütüphanesi yüklendi: {Commands.Commands.Count} komut.");
        }
        catch (Exception ex)
        {
            Logger.Error("Komut kütüphanesi yüklenemedi.", ex);
        }

        // Kayıtlı ayarları uygula (tema + dil)
        var settings = SettingsService.Load();
        if (!string.IsNullOrEmpty(settings.Language))
        {
            LocalizationService.Instance.Language = settings.Language;
        }

        var theme = new ThemeService();
        if (settings.Theme == "Dark")
        {
            theme.Apply(ThemeService.AppTheme.Dark, Resources);
        }
        else
        {
            theme.Apply(ThemeService.AppTheme.Light, Resources);
        }
    }

    /// <summary>
    /// Uygulamayı UAC istemiyle yönetici olarak yeniden başlatır (TASK-014).
    /// Kullanıcı UAC'yi iptal ederse false döner ve mevcut örnek çalışmaya devam eder.
    /// </summary>
    public static bool RestartAsAdministrator()
    {
        const int errorCancelledByUser = 1223;

        var exePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
        {
            Logger?.Error("Yönetici olarak yeniden başlatma: çalıştırılabilir dosya yolu bulunamadı.");
            return false;
        }

        try
        {
            using var proc = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = Path.GetDirectoryName(exePath) ?? string.Empty
            });

            if (proc is null)
            {
                return false;
            }

            Logger?.Information("Uygulama yönetici olarak yeniden başlatılıyor.");
            Current.Shutdown();
            return true;
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == errorCancelledByUser)
        {
            return false;
        }
        catch (Exception ex)
        {
            Logger?.Error("Yönetici olarak yeniden başlatma başarısız.", ex);
            return false;
        }
    }

    /// <returns>Başarısız görünüm sayısı (0 = hepsi geçti).</returns>
    private int RunSmokeTest()
    {
        var views = new System.Windows.Controls.UserControl[]
        {
            new Views.DashboardView(),
            new Views.WindowsToolsView(),
            new Views.CommandLibraryView(),
            new Views.NetworkToolboxView(),
            new Views.ServiceManagerView(),
            new Views.ProcessManagerView(),
            new Views.StorageManagerView(),
            new Views.UsersGroupsView(),
            new Views.RepairCenterView(),
            new Views.EnvironmentVariablesView(),
            new Views.SettingsView(),
            new Views.AboutView()
        };

        var failures = 0;
        var size = new System.Windows.Size(1200, 800);
        foreach (var view in views)
        {
            try
            {
                view.Measure(size);
                view.Arrange(new System.Windows.Rect(new System.Windows.Point(0, 0), size));
                view.UpdateLayout();
                Logger.Information($"SMOKE OK: {view.GetType().Name}");
            }
            catch (Exception ex)
            {
                failures++;
                Logger.Error($"SMOKE FAIL: {view.GetType().Name} — {ex}");
            }
        }

        Logger.Information($"SMOKE RESULT: {views.Length - failures}/{views.Length} geçti.");
        return failures;
    }

    /// <summary>
    /// Arka plan thread'inden de güvenle çağrılabilen hata bildirimi.
    /// Dispatcher erişilemezse sessizce geçilir (log zaten yazıldı).
    /// </summary>
    private void ShowCrashDialog(string message, string title, System.Windows.MessageBoxImage image)
    {
        try
        {
            var dispatcher = System.Windows.Threading.Dispatcher.FromThread(
                System.Threading.Thread.CurrentThread) ?? Dispatcher;
            if (dispatcher.CheckAccess())
            {
                System.Windows.MessageBox.Show(message, title,
                    System.Windows.MessageBoxButton.OK, image);
            }
            else
            {
                dispatcher.Invoke(() => System.Windows.MessageBox.Show(message, title,
                    System.Windows.MessageBoxButton.OK, image));
            }
        }
        catch
        {
            // Bildirim gösterilemezse log yeterlidir.
        }
    }

    private void SubscribeToGlobalExceptions()
    {
        DispatcherUnhandledException += (_, e) =>
        {
            var ex = e.Exception;
            var detail = ex?.ToString() ?? "bilinmeyen";
            if (ex is System.Windows.Markup.XamlParseException xaml
                && xaml.LineNumber > 0)
            {
                detail += $" | Xaml: satır {xaml.LineNumber}, konum {xaml.LinePosition}, URI: {xaml.BaseUri}";
            }
            Logger?.Error("Yakalanmayan UI hatası: " + detail);
            try
            {
                var msg = $"Beklenmeyen bir hata oluştu: {ex?.Message ?? "Bilinmeyen hata"}\n" +
                          "Devam etmek ister misiniz?";
                var result = System.Windows.MessageBox.Show(msg, "Uygulama Hatası",
                    System.Windows.MessageBoxButton.YesNo,
                    System.Windows.MessageBoxImage.Error);
                if (result == System.Windows.MessageBoxResult.Yes)
                {
                    e.Handled = true;
                }
                else
                {
                    Current.Shutdown(-1);
                }
            }
            catch
            {
                e.Handled = true;
            }
        };

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            var ex = e.ExceptionObject as Exception;
            Logger?.Error("Yakalanmayan uygulama hatası: " + (ex?.ToString() ?? "bilinmeyen"), ex);
            ShowCrashDialog(
                "Uygulama kritik bir hatayla karşılaştı.\n" +
                "Log dosyalarını kontrol edin.", "Uygulama Hatası",
                System.Windows.MessageBoxImage.Error);
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            var ex = e.Exception?.GetBaseException();
            Logger?.Error("İzlenmeyen görev hatası: " + (ex?.ToString() ?? "bilinmeyen"), ex);
            e.SetObserved();
        };
    }
}