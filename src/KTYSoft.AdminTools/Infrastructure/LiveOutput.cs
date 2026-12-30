using System.Text;
using KTYSoft.AdminTools.Core.CommandExecution;

namespace KTYSoft.AdminTools.Infrastructure;

/// <summary>
/// Canlı komut çıktısını tek metinde toplar. Binlerce satırlık çıktıda her satır için
/// metin kutusunu yeniden çizmemek adına ekranı en fazla 100 ms'de bir günceller.
/// UI thread'inde oluşturulmalıdır.
/// </summary>
public sealed class LiveOutput
{
    private const int IntervalMilliseconds = 100;

    private readonly StringBuilder _text = new();
    private readonly Action<string> _publish;
    private long _lastPublish;

    public LiveOutput(Action<string> publish)
    {
        _publish = publish;
        Progress = new Progress<OutputLine>(Append);
    }

    public IProgress<OutputLine> Progress { get; }

    /// <summary>Beklemede kalan son satırları da ekrana yazar.</summary>
    public void Flush()
    {
        _lastPublish = Environment.TickCount64;
        _publish(_text.ToString());
    }

    private void Append(OutputLine line)
    {
        _text.AppendLine(line.Text);
        if (Environment.TickCount64 - _lastPublish >= IntervalMilliseconds)
        {
            Flush();
        }
    }
}
