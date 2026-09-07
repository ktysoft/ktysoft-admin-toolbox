using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using KTYSoft.AdminTools.Core.SystemInformation;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly Dictionary<string, object> _viewModels = new();

    public MainViewModel()
    {
        OpenWebsiteCommand = new RelayCommand(_ => OpenWebsite());
        LocalizationService.Instance.PropertyChanged += OnLanguageChanged;
        IsAdministrator = SystemInfoService.IsAdministrator();

        NavigationItems = new ObservableCollection<NavItem>
        {
            new() { Glyph = "\uE80F", TitleKey = "Nav.Dashboard", Target = nameof(DashboardViewModel) },
            new() { Glyph = "\uEC7A", TitleKey = "Nav.WindowsTools", Target = nameof(WindowsToolsViewModel) },
            new() { Glyph = "\uE756", TitleKey = "Nav.CommandLibrary", Target = nameof(CommandLibraryViewModel) },
            new() { Glyph = "\uE968", TitleKey = "Nav.NetworkToolbox", Target = nameof(NetworkToolboxViewModel) },
            new() { Glyph = "\uE950", TitleKey = "Nav.ServiceManager", Target = nameof(ServiceManagerViewModel) },
            new() { Glyph = "\uE77B", TitleKey = "Nav.ProcessManager", Target = nameof(ProcessManagerViewModel) },
            new() { Glyph = "\uEDA2", TitleKey = "Nav.StorageManager", Target = nameof(StorageManagerViewModel) },
            new() { Glyph = "\uE716", TitleKey = "Nav.UsersGroups", Target = nameof(UsersGroupsViewModel) },
            new() { Glyph = "\uE90F", TitleKey = "Nav.RepairCenter", Target = nameof(RepairCenterViewModel) },
            new() { Glyph = "\uE945", TitleKey = "Nav.EnvironmentVars", Target = nameof(EnvironmentVariablesViewModel) },
            new() { Glyph = "\uE713", TitleKey = "Nav.Settings", Target = nameof(SettingsViewModel) },
            new() { Glyph = "\uE946", TitleKey = "Nav.About", Target = nameof(AboutViewModel) }
        };

        SelectNavigation(NavigationItems.First());
        _selectedNav = NavigationItems.First();
    }

    public ObservableCollection<NavItem> NavigationItems { get; }

    public bool IsAdministrator { get; }

    /// <summary>Kenar çubuğunda sürüm numarasının altında gösterilen site adresi.</summary>
    public string Website => "ktysoft.com.tr";

    public RelayCommand OpenWebsiteCommand { get; }

    /// <summary>Csproj'daki &lt;Version&gt; değerinden okunan sürüm (ör. "v0.1.0").</summary>
    public string AppVersion { get; } = GetAppVersion();

    internal static string GetAppVersion()
    {
        var info = typeof(MainViewModel).Assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion;

        if (string.IsNullOrWhiteSpace(info))
        {
            var v = typeof(MainViewModel).Assembly.GetName().Version;
            info = v is null ? "0.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
        }

        // SDK, InformationalVersion'a "+<commit-hash>" ekleyebilir; kullanıcıya gösterilmez.
        var plus = info.IndexOf('+');
        if (plus > 0)
        {
            info = info[..plus];
        }

        return "v" + info;
    }

    private NavItem? _selectedNav;
    public NavItem? SelectedNav
    {
        get => _selectedNav;
        set
        {
            if (value != null && _selectedNav != value)
            {
                _selectedNav = value;
                SelectNavigation(value);
            }
        }
    }

    private string _appTitle = LocalizationService.Instance["App.Title"];
    public string AppTitle
    {
        get => _appTitle;
        private set => SetProperty(ref _appTitle, value);
    }

    private object? _currentViewModel;
    public object? CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

    private void SelectNavigation(NavItem item)
    {
        foreach (var n in NavigationItems)
        {
            n.IsSelected = ReferenceEquals(n, item);
        }

        CurrentViewModel = GetOrCreate(item.Target);
    }

    /// <summary>
    /// Kenar çubuğundaki site bağlantısı: Hakkımızda sayfasına gider ve
    /// siteyi harici pencere yerine uygulama içindeki gömülü tarayıcıda açar.
    /// </summary>
    private void OpenWebsite()
    {
        var aboutItem = NavigationItems.FirstOrDefault(n => n.Target == nameof(AboutViewModel));
        if (aboutItem != null)
        {
            SelectedNav = aboutItem;
            // Zaten Hakkımızda sayfasındaysa SelectedNav değişmez; yine de gömülü siteyi aç.
            if (CurrentViewModel is not AboutViewModel)
            {
                SelectNavigation(aboutItem);
            }
        }

        if (CurrentViewModel is AboutViewModel aboutVm)
        {
            aboutVm.OpenWebsite();
        }
    }

    private object GetOrCreate(string target)
    {
        if (_viewModels.TryGetValue(target, out var existing))
        {
            return existing;
        }

        object vm = target switch
        {
            nameof(DashboardViewModel) => new DashboardViewModel(),
            nameof(WindowsToolsViewModel) => new WindowsToolsViewModel(),
            nameof(CommandLibraryViewModel) => new CommandLibraryViewModel(),
            nameof(NetworkToolboxViewModel) => new NetworkToolboxViewModel(),
            nameof(ServiceManagerViewModel) => new ServiceManagerViewModel(),
            nameof(ProcessManagerViewModel) => new ProcessManagerViewModel(),
            nameof(StorageManagerViewModel) => new StorageManagerViewModel(),
            nameof(UsersGroupsViewModel) => new UsersGroupsViewModel(),
            nameof(RepairCenterViewModel) => new RepairCenterViewModel(),
            nameof(EnvironmentVariablesViewModel) => new EnvironmentVariablesViewModel(),
            nameof(SettingsViewModel) => new SettingsViewModel(),
            nameof(AboutViewModel) => new AboutViewModel(),
            _ => throw new InvalidOperationException($"Bilinmeyen görünüm hedefi: {target}")
        };
        _viewModels[target] = vm;
        return vm;
    }

    private void OnLanguageChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "Item")
        {
            AppTitle = LocalizationService.Instance["App.Title"];
            foreach (var n in NavigationItems)
            {
                n.NotifyTitleChanged();
            }
        }
    }
}