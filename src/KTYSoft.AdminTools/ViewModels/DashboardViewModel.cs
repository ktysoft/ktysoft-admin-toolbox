using System.Collections.ObjectModel;
using System.Text;
using KTYSoft.AdminTools.Core.SystemInformation;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class DashboardViewModel : ObservableObject
{
    private readonly SystemInfoService _systemInfo = new();
    private bool _isLoaded;

    public DashboardViewModel()
    {
        RefreshCommand = new RelayCommand(async _ => await LoadAsync(force: true), () => !IsLoading);
        ExportCommand = new RelayCommand(_ => Export(), () => Rows.Count > 0 && !IsLoading);
        LocalizationService.Instance.PropertyChanged += (_, _) => BuildRows();
    }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand ExportCommand { get; }

    public ObservableCollection<InfoRow> Rows { get; } = new();

    private bool _isLoading;
    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
                ExportCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private string? _errorMessage;
    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    private string? _statusMessage;
    public string? StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public DashboardInfo? Info { get; private set; }

    /// <summary>
    /// Sistem özetini yükler. Görünüm ilk açıldığında otomatik çağrılır;
    /// tekrar yüklemek için <paramref name="force"/> kullanılır (Yenile butonu).
    /// </summary>
    public async Task LoadAsync(bool force = false)
    {
        if (IsLoading || (_isLoaded && !force))
        {
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        StatusMessage = null;
        try
        {
            var info = await _systemInfo.GetDashboardInfoAsync();
            Info = info;
            BuildRows();
            _isLoaded = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            App.Logger?.Error("Dashboard bilgileri alınamadı.", ex);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void BuildRows()
    {
        if (Info == null)
        {
            return;
        }

        var loc = LocalizationService.Instance;
        var rows = new List<InfoRow>
        {
            new(loc["Dash.ComputerName"], Info.ComputerName),
            new(loc["Dash.WindowsVersion"], Info.WindowsVersion),
            new(loc["Dash.WindowsBuild"], Info.WindowsBuild),
            new(loc["Dash.Cpu"], Info.Cpu),
            new(loc["Dash.Ram"], Info.Ram),
            new(loc["Dash.Architecture"], Info.Architecture),
            new(loc["Dash.Uptime"], string.Format(loc["Dash.UptimeFormat"], Info.Uptime.Days, Info.Uptime.Hours, Info.Uptime.Minutes)),
            new(loc["Dash.ActiveUser"], Info.ActiveUser),
            new(loc["Dash.LocalIp"], Info.LocalIp),
            new(loc["Dash.MacAddress"], Info.MacAddress),
            new(loc["Dash.DiskUsage"], Info.DiskUsage),
            new(loc["Dash.NetworkStatus"], Info.HasNetwork ? loc["Dash.Connected"] : loc["Dash.Disconnected"]),
            new(loc["Dash.FirewallStatus"], loc[$"Dash.Protection.{Info.FirewallStatus}"]),
            new(loc["Dash.DefenderStatus"], loc[$"Dash.Protection.{Info.DefenderStatus}"]),
            new(loc["Set.AdminStatus"], Info.IsAdministrator ? loc["Dash.AdminYes"] : loc["Dash.AdminNo"])
        };

        Rows.Clear();
        foreach (var row in rows)
        {
            Rows.Add(row);
        }

        ExportCommand.RaiseCanExecuteChanged();
    }

    /// <summary>
    /// Görünen satırları düz metin rapor olarak üretir (TXT export).
    /// </summary>
    public string BuildReportText()
    {
        var loc = LocalizationService.Instance;
        var sb = new StringBuilder();
        sb.AppendLine($"{loc["App.Title"]} - {loc["Dash.Title"]}");
        sb.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine(new string('-', 60));

        var labelWidth = Rows.Count == 0 ? 0 : Rows.Max(r => r.Label.Length);
        foreach (var row in Rows)
        {
            sb.Append(row.Label.PadRight(labelWidth)).Append(" : ").AppendLine(row.Value);
        }

        return sb.ToString();
    }

    private void Export()
    {
        var loc = LocalizationService.Instance;
        var path = DialogService.SaveTextFile(
            $"admintoolbox-system-summary-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
            BuildReportText(),
            loc["Out.SaveDialogTitle"]);

        if (path != null)
        {
            StatusMessage = loc["Out.Saved"];
        }
    }
}

public sealed class InfoRow
{
    public InfoRow(string label, string value)
    {
        Label = label;
        Value = value;
    }

    public string Label { get; }
    public string Value { get; }
}
