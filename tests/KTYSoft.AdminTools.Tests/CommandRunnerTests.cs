using KTYSoft.AdminTools.Core.CommandExecution;
using KTYSoft.AdminTools.Core.Models;
using KTYSoft.AdminTools.Core.SystemInformation;

namespace KTYSoft.AdminTools.Tests;

public sealed class CommandRunnerTests
{
    private readonly CommandRunner _runner = new();

    [Fact]
    public async Task RunAsync_SimpleCmd_CapturesStdOutAndExitCode()
    {
        var result = await _runner.RunAsync("echo merhaba", CommandShell.Cmd, requiresAdmin: false);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("merhaba", result.StdOut);
        Assert.False(result.RequiresElevation);
        Assert.False(result.TimedOut);
    }

    [Fact]
    public async Task RunAsync_NonZeroExit_IsReported()
    {
        var result = await _runner.RunAsync("exit 3", CommandShell.Cmd, requiresAdmin: false);

        Assert.Equal(3, result.ExitCode);
    }

    [Fact]
    public async Task RunAsync_Progress_ReceivesLinesLive()
    {
        var lines = new List<string>();
        var progress = new SynchronousProgress<OutputLine>(l => lines.Add(l.Text));

        var result = await _runner.RunAsync(
            "echo satir1 && echo satir2", CommandShell.Cmd, requiresAdmin: false,
            progress: progress);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(lines, l => l.Contains("satir1"));
        Assert.Contains(lines, l => l.Contains("satir2"));
    }

    [Fact]
    public async Task RunAsync_Timeout_KillsAndReportsTimedOut()
    {
        var result = await _runner.RunAsync(
            "ping -n 30 127.0.0.1", CommandShell.Cmd, requiresAdmin: false,
            timeout: TimeSpan.FromMilliseconds(500));

        Assert.True(result.TimedOut);
    }

    [Fact]
    public async Task RunAsync_Cancel_ReportsCancelled()
    {
        using var cts = new CancellationTokenSource(300);
        var result = await _runner.RunAsync(
            "ping -n 30 127.0.0.1", CommandShell.Cmd, requiresAdmin: false,
            cancellationToken: cts.Token);

        Assert.True(result.Cancelled);
        Assert.False(result.TimedOut);
    }

    [Fact]
    public async Task RunAsync_RequiresAdmin_WhenNotElevated_DoesNotRunAndFlagsElevation()
    {
        if (SystemInfoService.IsAdministrator())
        {
            // Test yükseltilmiş bir ortamda çalışıyorsa bu senaryo üretilemez.
            return;
        }

        var result = await _runner.RunAsync("echo asla", CommandShell.Cmd, requiresAdmin: true);

        Assert.True(result.RequiresElevation);
        Assert.Equal(string.Empty, result.StdOut);
        Assert.NotEqual(0, result.ExitCode);
    }

    [Fact]
    public async Task RunAsync_Cmd_KeepsQuotesIntact()
    {
        var result = await _runner.RunAsync("echo \"a b\"", CommandShell.Cmd, requiresAdmin: false);

        Assert.Equal("\"a b\"", result.StdOut);
    }

    [Theory]
    [InlineData(CommandShell.Cmd, "echo çğıöşüÇĞİÖŞÜ")]
    [InlineData(CommandShell.PowerShell, "Write-Output 'çğıöşüÇĞİÖŞÜ'")]
    public async Task RunAsync_TurkishCharacters_AreNotCorrupted(CommandShell shell, string command)
    {
        // OEM kod sayfası bu harfleri içermeyen sistemlerde (ör. İngilizce CI) cmd çıktısı karşılaştırılamaz.
        if (shell == CommandShell.Cmd && System.Globalization.CultureInfo.InstalledUICulture.TwoLetterISOLanguageName != "tr")
        {
            return;
        }

        var result = await _runner.RunAsync(command, shell, requiresAdmin: false);

        Assert.Equal("çğıöşüÇĞİÖŞÜ", result.StdOut);
    }

    [Fact]
    public async Task RunAsync_InputWaitingTool_DoesNotHang()
    {
        var result = await _runner.RunAsync(
            "set /p x=", CommandShell.Cmd, requiresAdmin: false, timeout: TimeSpan.FromSeconds(20));

        Assert.False(result.TimedOut);
    }

    [Fact]
    public async Task RunExecutableAsync_DoesNotInterpretShellCharacters()
    {
        var result = await _runner.RunExecutableAsync("cmd.exe", new[] { "/d", "/c", "exit", "4" });
        var missing = await _runner.RunExecutableAsync("hostname & whoami", Array.Empty<string>());

        Assert.Equal(4, result.ExitCode);
        Assert.False(string.IsNullOrEmpty(missing.ErrorMessage));
    }

    /// <summary>Progress&lt;T&gt; SynchronizationContext'e bağlıdır; testte senkron sürüm kullanılır.</summary>
    private sealed class SynchronousProgress<T> : IProgress<T>
    {
        private readonly Action<T> _handler;
        public SynchronousProgress(Action<T> handler) => _handler = handler;
        public void Report(T value) => _handler(value);
    }
}
