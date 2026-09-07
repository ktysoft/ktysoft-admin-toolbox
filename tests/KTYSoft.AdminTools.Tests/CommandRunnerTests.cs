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
        var result = await _runner.RunAsync("echo merhaba", CommandShell.Cmd, requiresAdmin: false, arguments: null);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("merhaba", result.StdOut);
        Assert.False(result.RequiresElevation);
        Assert.False(result.TimedOut);
    }

    [Fact]
    public async Task RunAsync_NonZeroExit_IsReported()
    {
        var result = await _runner.RunAsync("exit 3", CommandShell.Cmd, requiresAdmin: false, arguments: null);

        Assert.Equal(3, result.ExitCode);
    }

    [Fact]
    public async Task RunAsync_Progress_ReceivesLinesLive()
    {
        var lines = new List<string>();
        var progress = new SynchronousProgress<string>(lines.Add);

        var result = await _runner.RunAsync(
            "echo satir1 && echo satir2", CommandShell.Cmd, requiresAdmin: false, arguments: null,
            progress: progress);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(lines, l => l.Contains("satir1"));
        Assert.Contains(lines, l => l.Contains("satir2"));
    }

    [Fact]
    public async Task RunAsync_Timeout_KillsAndReportsTimedOut()
    {
        var result = await _runner.RunAsync(
            "ping -n 30 127.0.0.1", CommandShell.Cmd, requiresAdmin: false, arguments: null,
            timeout: TimeSpan.FromMilliseconds(500));

        Assert.True(result.TimedOut);
    }

    [Fact]
    public async Task RunAsync_Cancel_ReportsCancelled()
    {
        using var cts = new CancellationTokenSource(300);
        var result = await _runner.RunAsync(
            "ping -n 30 127.0.0.1", CommandShell.Cmd, requiresAdmin: false, arguments: null,
            cancellationToken: cts.Token);

        Assert.True(result.Cancelled || result.TimedOut);
    }

    [Fact]
    public async Task RunAsync_RequiresAdmin_WhenNotElevated_DoesNotRunAndFlagsElevation()
    {
        if (SystemInfoService.IsAdministrator())
        {
            // Test yükseltilmiş bir ortamda çalışıyorsa bu senaryo üretilemez.
            return;
        }

        var result = await _runner.RunAsync("echo asla", CommandShell.Cmd, requiresAdmin: true, arguments: null);

        Assert.True(result.RequiresElevation);
        Assert.Equal(string.Empty, result.StdOut);
        Assert.NotEqual(0, result.ExitCode);
    }

    [Theory]
    [InlineData("a & b")]
    [InlineData("a | b")]
    [InlineData("a; b")]
    [InlineData("$(x)")]
    [InlineData("a`b")]
    public async Task RunAsync_InjectionCharactersInArguments_AreRejected(string badArg)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _runner.RunAsync("echo", CommandShell.Cmd, requiresAdmin: false, arguments: new[] { badArg }));
    }

    /// <summary>Progress&lt;T&gt; SynchronizationContext'e bağlıdır; testte senkron sürüm kullanılır.</summary>
    private sealed class SynchronousProgress<T> : IProgress<T>
    {
        private readonly Action<T> _handler;
        public SynchronousProgress(Action<T> handler) => _handler = handler;
        public void Report(T value) => _handler(value);
    }
}
