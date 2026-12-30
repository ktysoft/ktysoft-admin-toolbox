using KTYSoft.AdminTools.Core.CommandExecution;
using KTYSoft.AdminTools.Core.Networking;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

/// <summary>
/// Ağ araçları ViewModel'i (TASK-007).
/// </summary>
public sealed class NetworkToolboxViewModel : ObservableObject
{
    // tracert en kötü durumda 30 durak x 3 deneme x 4 sn bekler.
    private static readonly TimeSpan ToolTimeout = TimeSpan.FromMinutes(6);

    private readonly CommandRunner _runner = new();
    private CancellationTokenSource? _cts;

    public NetworkToolboxViewModel()
    {
        RunPingCommand = HostTool("ping", "-n", "4");
        RunTraceRouteCommand = HostTool("tracert", "-d");
        RunDnsLookupCommand = HostTool("nslookup");
        RunFlushDnsCommand = Tool("ipconfig", "/flushdns");
        RunIpConfigCommand = Tool("ipconfig", "/all");
        RunActiveConnectionsCommand = Tool("netstat", "-ano");
        RunArpCommand = Tool("arp", "-a");
        RunRouteCommand = Tool("route", "print");
        RunGetmacCommand = Tool("getmac", "/v");
        RunDnsCacheCommand = Tool("ipconfig", "/displaydns");

        CancelCommand = new RelayCommand(_ => _cts?.Cancel(), () => IsRunning);
        TestPortCommand = new RelayCommand(async _ => await TestPortAsync(), () => !IsPortTesting);
        CopyOutputCommand = new RelayCommand(_ => CopyOutput(), () => HasOutput);
        ExportOutputCommand = new RelayCommand(_ => ExportOutput(), () => HasOutput);
    }

    public RelayCommand RunPingCommand { get; }
    public RelayCommand RunTraceRouteCommand { get; }
    public RelayCommand RunDnsLookupCommand { get; }
    public RelayCommand RunFlushDnsCommand { get; }
    public RelayCommand RunIpConfigCommand { get; }
    public RelayCommand RunActiveConnectionsCommand { get; }
    public RelayCommand RunArpCommand { get; }
    public RelayCommand RunRouteCommand { get; }
    public RelayCommand RunGetmacCommand { get; }
    public RelayCommand RunDnsCacheCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand TestPortCommand { get; }
    public RelayCommand CopyOutputCommand { get; }
    public RelayCommand ExportOutputCommand { get; }

    private string _host = "google.com";
    public string Host
    {
        get => _host;
        set => SetProperty(ref _host, value);
    }

    private string _port = "443";
    public string Port
    {
        get => _port;
        set => SetProperty(ref _port, value);
    }

    private string _result = string.Empty;
    public string Result
    {
        get => _result;
        private set
        {
            if (SetProperty(ref _result, value))
            {
                OnPropertyChanged(nameof(HasResult));
            }
        }
    }

    public bool HasResult => !string.IsNullOrEmpty(Result);

    private bool _isPortTesting;
    public bool IsPortTesting
    {
        get => _isPortTesting;
        private set
        {
            if (SetProperty(ref _isPortTesting, value))
            {
                TestPortCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private bool _isRunning;
    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                CancelCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private string _output = string.Empty;
    public string Output
    {
        get => _output;
        private set
        {
            if (SetProperty(ref _output, value))
            {
                OnPropertyChanged(nameof(HasOutput));
                CopyOutputCommand.RaiseCanExecuteChanged();
                ExportOutputCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool HasOutput => !string.IsNullOrEmpty(Output);

    private string _status = string.Empty;
    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    private RelayCommand Tool(string fileName, params string[] args) =>
        new(async _ => await RunAsync(fileName, args));

    private RelayCommand HostTool(string fileName, params string[] args) => new(async _ =>
    {
        var host = Host.Trim();
        if (!NetworkHelpers.IsValidHost(host))
        {
            Status = LocalizationService.Instance["Err.InvalidHost"];
            return;
        }

        await RunAsync(fileName, [.. args, host]);
    });

    private async Task RunAsync(string fileName, string[] args)
    {
        if (IsRunning)
        {
            return;
        }

        var loc = LocalizationService.Instance;
        using var cts = new CancellationTokenSource();
        _cts = cts;
        IsRunning = true;
        Status = loc["Common.Working"];
        Output = string.Empty;

        try
        {
            var live = new LiveOutput(text => Output = text);
            var result = await _runner.RunExecutableAsync(fileName, args, cts.Token, ToolTimeout, live.Progress);
            live.Flush();
            Status = result switch
            {
                { Cancelled: true } => loc["Err.OperationCancelled"],
                { TimedOut: true } => loc["Err.Timeout"],
                { ErrorMessage: { Length: > 0 } error } => error,
                _ => $"{loc["Common.ExitCode"]}: {result.ExitCode}"
            };
        }
        finally
        {
            _cts = null;
            IsRunning = false;
        }
    }

    private void CopyOutput()
    {
        var loc = LocalizationService.Instance;
        Status = DialogService.CopyToClipboard(Output) ? loc["Out.Copied"] : loc["Out.CopyFailed"];
    }

    private void ExportOutput()
    {
        var loc = LocalizationService.Instance;
        var path = DialogService.SaveTextFile(
            $"admintoolbox-network-{DateTime.Now:yyyyMMdd-HHmmss}.txt", Output, loc["Out.SaveDialogTitle"]);
        if (path != null)
        {
            Status = loc["Out.Saved"];
        }
    }

    private async Task TestPortAsync()
    {
        var loc = LocalizationService.Instance;
        var host = Host.Trim();
        if (!NetworkHelpers.IsValidHost(host) || !NetworkHelpers.IsValidPort(Port, out var port))
        {
            Result = loc["Err.InvalidInput"];
            return;
        }

        IsPortTesting = true;
        Result = loc["Common.Working"];
        try
        {
            Result = await PortTester.TestAsync(host, port) switch
            {
                PortTestResult.Open => loc["Net.Open"],
                PortTestResult.Closed => loc["Net.Closed"],
                PortTestResult.TimedOut => loc["Net.Timeout"],
                _ => loc["Net.Error"]
            };
        }
        finally
        {
            IsPortTesting = false;
        }
    }
}
