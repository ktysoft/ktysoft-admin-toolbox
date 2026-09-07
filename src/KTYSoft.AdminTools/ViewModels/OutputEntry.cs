using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

/// <summary>
/// Çıktı görüntüleyicide satır olarak gösterilen mesaj (TASK-018).
/// Semantik renklendirme için tür bilgisi taşır.
/// </summary>
public enum OutputKind
{
    Information,
    Success,
    Warning,
    Error
}

public sealed class OutputEntry : ObservableObject
{
    public OutputEntry(string text, OutputKind kind)
    {
        Text = text;
        Kind = kind;
    }

    public string Text { get; }
    public OutputKind Kind { get; }

    private bool _isVisible = true;
    public bool IsVisible
    {
        get => _isVisible;
        set => SetProperty(ref _isVisible, value);
    }
}