using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using KTYSoft.AdminTools.Core.Networking;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

/// <summary>
/// Ağ araçları ViewModel'i (TASK-007).
/// </summary>
public sealed class NetworkToolboxViewModel : ObservableObject
{
    private readonly Core.CommandExecution.AsyncCommandRunner _runner = new();

    public NetworkToolboxViewModel()
    {
        RunPingCommand = new RelayCommand(async _ => await RunNetworkToolAsync("ping", Host, BuildPingArgs()));
        RunTraceRouteCommand = new RelayCommand(async _ => await RunNetworkToolAsync("tracert", Host, BuildTraceRouteArgs()));
        RunDnsLookupCommand = new RelayCommand(async _ => await RunNetworkToolAsync("nslookup", Host, new[] { Host }));
        RunFlushDnsCommand = new RelayCommand(async _ => await RunSimpleCommandAsync("ipconfig /flushdns"));
        RunIpConfigCommand = new RelayCommand(async _ => await RunSimpleCommandAsync("ipconfig /all"));
        RunActiveConnectionsCommand = new RelayCommand(async _ => await RunSimpleCommandAsync("netstat -ano"));
        RunArpCommand = new RelayCommand(async _ => await RunSimpleCommandAsync("arp -a"));
        RunRouteCommand = new RelayCommand(async _ => await RunSimpleCommandAsync("route print"));
        RunGetmacCommand = new RelayCommand(async _ => await RunSimpleCommandAsync("getmac"));
        RunDhcpCommand = new RelayCommand(async _ => await RunSimpleCommandAsync("ipconfig /all"));

        TestPortCommand = new RelayCommand(async _ => await TestPortAsync());
        CopyOutputCommand = new RelayCommand(_ => CopyOutput(), () => HasOutput);
        ExportOutputCommand = new RelayCommand(_ => ExportOutput(), () => HasOutput);
    }

    public RelayCommand CopyOutputCommand { get; }
    public RelayCommand ExportOutputCommand { get; }

    public RelayCommand RunPingCommand { get; }
    public RelayCommand RunTraceRouteCommand { get; }
    public RelayCommand RunDnsLookupCommand { get; }
    public RelayCommand RunFlushDnsCommand { get; }
    public RelayCommand RunIpConfigCommand { get; }
    public RelayCommand RunActiveConnectionsCommand { get; }
    public RelayCommand RunArpCommand { get; }
    public RelayCommand RunRouteCommand { get; }
    public RelayCommand RunGetmacCommand { get; }
    public RelayCommand RunDhcpCommand { get; }
    public RelayCommand TestPortCommand { get; }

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
        private set => SetProperty(ref _result, value);
    }

    private bool _isPortTesting;
    public bool IsPortTesting
    {
        get => _isPortTesting;
        private set => SetProperty(ref _isPortTesting, value);
    }

    public bool HasResult => !string.IsNullOrEmpty(Result);

    private string _output = string.Empty;
    public string Output
    {
        get => _output;
        private set
        {
            if (SetProperty(ref _output, value))
            {
                OnPropertyChanged(nameof(HasOutput));
                CopyOutputCommand?.RaiseCanExecuteChanged();
                ExportOutputCommand?.RaiseCanExecuteChanged();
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

    private string[] BuildPingArgs() => new[] { "-n", "4", Host };
    private string[] BuildTraceRouteArgs() => new[] { "-d", Host };

    private async Task RunNetworkToolAsync(string tool, string host, string[] args)
    {
        if (!NetworkHelpers.IsValidHost(host))
        {
            Status = LocalizationService.Instance["Err.InvalidInput"];
            return;
        }

        if (tool == "ping")
        {
            Output = await _runner.RunCaptureAsync("ping", args);
        }
        else if (tool == "tracert")
        {
            Output = await _runner.RunCaptureAsync("tracert", args);
        }
        else if (tool == "nslookup")
        {
            Output = await _runner.RunCaptureAsync("nslookup", args);
        }
    }

    private async Task RunSimpleCommandAsync(string command)
    {
        Output = await _runner.RunCmdAsync(command);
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
            $"admintoolbox-network-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
            Output,
            loc["Out.SaveDialogTitle"]);

        if (path != null)
        {
            Status = loc["Out.Saved"];
        }
    }

    private async Task TestPortAsync()
    {
        if (!NetworkHelpers.IsValidHost(Host))
        {
            Result = LocalizationService.Instance["Err.InvalidInput"];
            return;
        }

        if (!NetworkHelpers.IsValidPort(Port, out var port))
        {
            Result = LocalizationService.Instance["Err.InvalidInput"];
            return;
        }

        IsPortTesting = true;
        try
        {
            var outcome = await PortTester.TestAsync(Host, port);
            Result = outcome switch
            {
                PortTestResult.Open => LocalizationService.Instance["Net.Open"],
                PortTestResult.Closed => LocalizationService.Instance["Net.Closed"],
                PortTestResult.TimedOut => LocalizationService.Instance["Net.Timeout"],
                _ => LocalizationService.Instance["Net.Error"]
            };
        }
        finally
        {
            IsPortTesting = false;
        }

        OnPropertyChanged(nameof(HasResult));
    }
}