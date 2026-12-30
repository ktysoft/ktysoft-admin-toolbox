using System.Collections.ObjectModel;
using System.Diagnostics;
using KTYSoft.AdminTools.Core.Users;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class UsersGroupsViewModel : ObservableObject
{
    public UsersGroupsViewModel()
    {
        RefreshCommand = new RelayCommand(_ => RefreshAsync(), () => !IsBusy);
        OpenUserMgmtCommand = new RelayCommand(_ => OpenUserManagement());
        _ = RefreshAsync();
    }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand OpenUserMgmtCommand { get; }

    public ObservableCollection<LocalUserItem> Users { get; } = new();
    public ObservableCollection<LocalGroupItem> Groups { get; } = new();

    private LocalGroupItem? _selectedGroup;
    public LocalGroupItem? SelectedGroup
    {
        get => _selectedGroup;
        set => SetProperty(ref _selectedGroup, value);
    }

    private bool _hasGroups;
    public bool HasGroups
    {
        get => _hasGroups;
        private set => SetProperty(ref _hasGroups, value);
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public void RefreshAll()
    {
        _ = RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusText = LocalizationService.Instance["Common.Loading"];
        try
        {
            // Grup üyeleri tek tek sorgulanır; UI thread'ini dondurmasın diye arka planda çalışır.
            var users = await Task.Run(LocalUsersService.GetUsers);
            var groups = await Task.Run(LocalUsersService.GetGroups);

            Users.Clear();
            foreach (var u in users)
            {
                Users.Add(u);
            }

            Groups.Clear();
            foreach (var g in groups)
            {
                Groups.Add(g);
            }

            HasGroups = Groups.Count > 0;
            SelectedGroup = Groups.FirstOrDefault();
            StatusText = Users.Count == 0 && Groups.Count == 0
                ? LocalizationService.Instance["Usr.NoData"]
                : string.Format(LocalizationService.Instance["Usr.Count"], Users.Count, Groups.Count);
        }
        catch (Exception ex)
        {
            StatusText = ex.Message;
            App.Logger?.Error("Kullanıcı/grup bilgileri alınamadı.", ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static void OpenUserManagement()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "control.exe",
                Arguments = "userpasswords2",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            App.Logger?.Warning($"Kullanıcı yönetimi açılamadı — {ex.Message}");
        }
    }
}
