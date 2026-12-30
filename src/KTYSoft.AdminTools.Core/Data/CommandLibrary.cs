using System.Text.Json;
using KTYSoft.AdminTools.Core.Models;

namespace KTYSoft.AdminTools.Core.Data;

/// <summary>
/// Gömülü commands.json dosyasından yüklenen merkezi komut kütüphanesi (TASK-004).
/// </summary>
public sealed class CommandLibrary
{
    private const string EmbeddedResourceName = "KTYSoft.AdminTools.Core.Data.commands.json";

    private readonly List<CommandDefinition> _commands = new();
    private readonly object _lock = new();

    public bool IsLoaded
    {
        get
        {
            lock (_lock)
            {
                return _commands.Count > 0;
            }
        }
    }

    public IReadOnlyList<CommandDefinition> Commands
    {
        get
        {
            lock (_lock)
            {
                return _commands.ToList();
            }
        }
    }

    public IReadOnlyList<string> Categories =>
        Commands.Select(c => c.Category).Distinct().OrderBy(c => c).ToList();

    public void LoadEmbedded()
    {
        using var stream = typeof(CommandLibrary).Assembly.GetManifestResourceStream(EmbeddedResourceName)
            ?? throw new InvalidOperationException($"Gömülü komut verisi bulunamadı: {EmbeddedResourceName}");
        using var reader = new StreamReader(stream);
        LoadJson(reader.ReadToEnd());
    }

    public void LoadJson(string json)
    {
        var list = JsonSerializer.Deserialize<List<CommandDefinition>>(json, JsonDefaults.Options) ?? new();
        for (var i = 0; i < list.Count; i++)
        {
            if (string.IsNullOrEmpty(list[i].Id))
            {
                list[i].Id = $"cmd-{i}";
            }
        }

        lock (_lock)
        {
            _commands.Clear();
            _commands.AddRange(list);
        }
    }

    public IReadOnlyList<CommandDefinition> ByCategory(string category) =>
        Commands.Where(c => string.Equals(c.Category, category, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>Boş sorgu tüm komutları döner. Türkçe ve İngilizce metinlerin ikisinde de arar.</summary>
    public IReadOnlyList<CommandDefinition> Search(string? query) =>
        Commands.Where(c => c.Matches(query)).ToList();
}
