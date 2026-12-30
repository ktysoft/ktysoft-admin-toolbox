namespace KTYSoft.AdminTools.Core.Networking;

/// <summary>
/// Ağ teşhis yardımcıları (TASK-007).
/// Kullanıcı girdisi güvenli şekilde doğrulanır; komut enjeksiyonu engellenir.
/// </summary>
public static class NetworkHelpers
{
    private const int MaxHostLength = 253;

    /// <summary>
    /// Host veya IP girişini doğrular. Yalnızca harf, rakam ve . - _ : kabul edilir;
    /// "-t" ya da "/?" gibi değerler araca parametre olarak geçemez.
    /// </summary>
    public static bool IsValidHost(string? host) =>
        !string.IsNullOrEmpty(host)
        && host.Length <= MaxHostLength
        && (char.IsLetterOrDigit(host[0]) || host[0] == ':')
        && host.All(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_' or ':');

    public static bool IsValidPort(string text, out int port)
        => int.TryParse(text, out port) && port is >= 1 and <= 65535;
}
