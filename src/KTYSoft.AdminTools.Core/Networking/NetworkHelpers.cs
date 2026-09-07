using System.Diagnostics;
using System.Net.NetworkInformation;

namespace KTYSoft.AdminTools.Core.Networking;

/// <summary>
/// Ağ teşhis yardımcıları (TASK-007).
/// Kullanıcı girdisi güvenli şekilde doğrulanır; komut enjeksiyonu engellenir.
/// </summary>
public static class NetworkHelpers
{
    /// <summary>
    /// Host veya IP girişini doğrular. Kabuk enjeksiyon karakterlerini engeller.
    /// </summary>
    public static bool IsValidHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        var forbidden = new[] { '&', '|', ';', '<', '>', '(', ')', '`', '"', '\'', ' ', '\r', '\n', '\t' };
        return host.IndexOfAny(forbidden) < 0 && host.Length <= 253;
    }

    public static bool IsValidPort(string text, out int port)
        => int.TryParse(text, out port) && port is >= 1 and <= 65535;

    public static void OpenLocation(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"\"{directory}\"",
            UseShellExecute = true
        });
    }
}