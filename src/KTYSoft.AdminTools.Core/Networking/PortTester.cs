using System.Net.Sockets;

namespace KTYSoft.AdminTools.Core.Networking;

public enum PortTestResult
{
    Open,
    Closed,
    TimedOut,
    Error
}

/// <summary>
/// TCP port testi yapar (TASK-007). Timeout ve cancellation desteklenir.
/// </summary>
public static class PortTester
{
    public static async Task<PortTestResult> TestAsync(
        string host,
        int port,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(host) || port < 1 || port > 65535)
        {
            return PortTestResult.Error;
        }

        var effectiveTimeout = timeout ?? TimeSpan.FromSeconds(10);
        using var client = new TcpClient();

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(effectiveTimeout);
            await client.ConnectAsync(host, port, cts.Token);
            return client.Connected ? PortTestResult.Open : PortTestResult.Closed;
        }
        catch (OperationCanceledException)
        {
            return cancellationToken.IsCancellationRequested
                ? PortTestResult.Error
                : PortTestResult.TimedOut;
        }
        catch (SocketException)
        {
            return PortTestResult.Closed;
        }
        catch (Exception)
        {
            return PortTestResult.Error;
        }
    }
}