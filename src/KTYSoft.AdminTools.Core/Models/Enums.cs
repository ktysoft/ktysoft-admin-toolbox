namespace KTYSoft.AdminTools.Core.Models;

/// <summary>
/// Risk seviyeleri. Tehlikeli işlemler için ekstra koruma uygulanır.
/// </summary>
public enum CommandRisk
{
    Safe,
    Warning,
    Dangerous
}

/// <summary>
/// Komutun çalıştırılacağı kabuk ortamı.
/// </summary>
public enum CommandShell
{
    Cmd,
    PowerShell
}
