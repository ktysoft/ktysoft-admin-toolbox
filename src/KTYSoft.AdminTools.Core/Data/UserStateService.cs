using KTYSoft.AdminTools.Core.Data;

namespace KTYSoft.AdminTools.Core.Models;

/// <summary>Çalıştırılan bir komutun geçmiş kaydı (TASK-017).</summary>
public sealed class HistoryEntry
{
    public DateTime Date { get; set; } = DateTime.Now;
    public string Command { get; set; } = string.Empty;
    public string CommandId { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int ExitCode { get; set; }
    public TimeSpan Duration { get; set; }
}

public sealed class UserData
{
    public List<string> Favorites { get; set; } = new();
    public List<HistoryEntry> History { get; set; } = new();
}

/// <summary>
/// Favoriler ve komut geçmişi (TASK-016, TASK-017). userdata.json dosyasında saklanır.
/// </summary>
public sealed class UserStateService
{
    private const int MaxHistory = 300;

    private readonly string _filePath;
    private readonly UserData _data;
    private readonly object _lock = new();

    public UserStateService(string dataDirectory)
    {
        _filePath = Path.Combine(dataDirectory, "userdata.json");
        _data = JsonStore.Load<UserData>(_filePath) ?? new UserData();
    }

    public IReadOnlyList<HistoryEntry> History
    {
        get
        {
            lock (_lock)
            {
                return _data.History.ToList();
            }
        }
    }

    public bool IsFavorite(string commandId)
    {
        lock (_lock)
        {
            return _data.Favorites.Contains(commandId);
        }
    }

    /// <returns>İşlem sonrası favori durumu.</returns>
    public bool ToggleFavorite(string commandId)
    {
        lock (_lock)
        {
            var added = !_data.Favorites.Remove(commandId);
            if (added)
            {
                _data.Favorites.Add(commandId);
            }

            Save();
            return added;
        }
    }

    public void AddHistory(HistoryEntry entry)
    {
        lock (_lock)
        {
            _data.History.Insert(0, entry);
            if (_data.History.Count > MaxHistory)
            {
                _data.History.RemoveRange(MaxHistory, _data.History.Count - MaxHistory);
            }

            Save();
        }
    }

    public void ClearHistory()
    {
        lock (_lock)
        {
            _data.History.Clear();
            Save();
        }
    }

    private void Save()
    {
        try
        {
            JsonStore.Save(_filePath, _data);
        }
        catch
        {
            // Kayıt hatası uygulamayı durdurmamalıdır.
        }
    }
}
