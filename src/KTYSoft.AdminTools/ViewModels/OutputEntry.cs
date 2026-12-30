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

// Sınıf olmalı: record eşitliği aynı metinli satırların seçimini karıştırır.
public sealed class OutputEntry(string text, OutputKind kind)
{
    public string Text { get; } = text;
    public OutputKind Kind { get; } = kind;
}
