namespace KTYSoft.AdminTools.Core.Models;

/// <summary>
/// Merkezi komut veri yapısı (TASK-004).
/// JSON dosyalarından yüklenir ve Command Library'de kullanılır.
/// </summary>
public sealed class CommandDefinition
{
    /// <summary>Komut metninde kullanıcının girdiği sunucu adının yerine geçtiği yer.</summary>
    public const string HostPlaceholder = "{host}";

    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? NameTr { get; set; }
    public string Category { get; set; } = CommandCategories.System;
    public string Description { get; set; } = string.Empty;
    public string? DescriptionTr { get; set; }
    public string Command { get; set; } = string.Empty;
    public CommandShell Shell { get; set; } = CommandShell.Cmd;
    public CommandRisk Risk { get; set; } = CommandRisk.Safe;
    public bool RequiresAdmin { get; set; }
    public bool RequiresRestart { get; set; }

    /// <summary>Boşsa çalıştırıcının varsayılan süresi (120 sn) geçerlidir.</summary>
    public int? TimeoutSeconds { get; set; }

    public List<string> Tags { get; set; } = new();
    public string? Documentation { get; set; }

    public bool RequiresHost => Command.Contains(HostPlaceholder, StringComparison.Ordinal);

    /// <summary>
    /// Sunucu adını komuta yerleştirir. Ad kabuk metnine girdiği için yalnızca
    /// <see cref="Networking.NetworkHelpers.IsValidHost"/> izin verdiği karakterler kabul edilir.
    /// </summary>
    public string BuildCommand(string? host)
    {
        if (!RequiresHost)
        {
            return Command;
        }

        var value = host?.Trim() ?? string.Empty;
        if (!Networking.NetworkHelpers.IsValidHost(value))
        {
            throw new ArgumentException("Geçersiz sunucu adı.", nameof(host));
        }

        return Command.Replace(HostPlaceholder, value, StringComparison.Ordinal);
    }

    public bool Matches(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var q = query.Trim();
        return new[] { Name, NameTr, Description, DescriptionTr, Category, Command }
            .Concat(Tags)
            .Any(v => v != null && v.Contains(q, StringComparison.CurrentCultureIgnoreCase));
    }
}
