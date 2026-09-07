using System.IO;
using System.Windows;
using KTYSoft.AdminTools.Core.Models;

namespace KTYSoft.AdminTools.Infrastructure;

/// <summary>
/// ViewModel katmanından kullanıcıya mesaj/onay gösterimi ve
/// pano / dosya kaydetme gibi sade UI hizmetleri.
/// </summary>
public static class DialogService
{
    private const string TextFileFilter = "Metin dosyası (*.txt)|*.txt|Tüm dosyalar (*.*)|*.*";

    public static void ShowInfo(string message, string title = "")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public static void ShowError(string message, string title = "")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public static bool Confirm(string message, string title = "", CommandRisk risk = CommandRisk.Warning)
    {
        var image = risk == CommandRisk.Dangerous ? MessageBoxImage.Warning : MessageBoxImage.Question;
        return MessageBox.Show(message, title, MessageBoxButton.YesNo, image) == MessageBoxResult.Yes;
    }

    /// <summary>
    /// Yönetici gerektiren bir işlem için yükseltme kontrolü (TASK-014).
    /// Uygulama zaten yönetici ise true döner. Değilse kullanıcıya
    /// "Yönetici olarak yeniden başlat?" sorar; onaylarsa uygulama yeniden başlatılır.
    /// Her durumda çağıran taraf false aldığında işlemi çalıştırmamalıdır.
    /// </summary>
    public static bool EnsureElevated(bool requiresAdmin, string operationTitle)
    {
        if (!requiresAdmin || Core.SystemInformation.SystemInfoService.IsAdministrator())
        {
            return true;
        }

        var loc = LocalizationService.Instance;
        var message = $"{loc["Err.NotAdmin"]}{Environment.NewLine}{Environment.NewLine}{loc["Adm.RestartPrompt"]}";
        if (Confirm(message, operationTitle))
        {
            if (!App.RestartAsAdministrator())
            {
                ShowInfo(loc["Adm.RestartCancelled"], operationTitle);
            }
        }

        return false;
    }

    /// <summary>
    /// Metni panoya kopyalar. Pano kilitliyse (başka uygulama kullanıyorsa) false döner.
    /// </summary>
    public static bool CopyToClipboard(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        try
        {
            Clipboard.SetText(text);
            return true;
        }
        catch (Exception ex)
        {
            App.Logger?.Warning($"Pano kopyalama hatası: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Kaydet iletişim kutusu açar ve metni UTF-8 TXT olarak yazar.
    /// Kullanıcı iptal ederse null, başarıda dosya yolu döner; hata durumunda kullanıcıya gösterir ve null döner.
    /// </summary>
    public static string? SaveTextFile(string suggestedFileName, string content, string dialogTitle)
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = dialogTitle,
            Filter = TextFileFilter,
            DefaultExt = ".txt",
            FileName = suggestedFileName
        };

        if (dlg.ShowDialog() != true)
        {
            return null;
        }

        try
        {
            File.WriteAllText(dlg.FileName, content, System.Text.Encoding.UTF8);
            return dlg.FileName;
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
            App.Logger?.Error("Dosya kaydedilemedi.", ex);
            return null;
        }
    }
}
