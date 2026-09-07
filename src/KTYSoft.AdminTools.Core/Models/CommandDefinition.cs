using System.Text.Json.Serialization;

namespace KTYSoft.AdminTools.Core.Models;

/// <summary>
/// Merkezi komut veri yapısı (TASK-004).
/// JSON dosyalarından yüklenir ve Command Library'de kullanılır.
/// </summary>
public sealed class CommandDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = CommandCategories.System;
    public string Description { get; set; } = string.Empty;
    public string Command { get; set; } = string.Empty;
    public CommandShell Shell { get; set; } = CommandShell.Cmd;
    public CommandRisk Risk { get; set; } = CommandRisk.Safe;
    public bool RequiresAdmin { get; set; }
    public bool RequiresRestart { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? Documentation { get; set; }

    /// <summary>Kullanıcı tarafından favorilere eklenip eklenmediğini gösterir (TASK-016).</summary>
    [JsonIgnore]
    public bool IsFavorite { get; set; }
}
