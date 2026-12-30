using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using KTYSoft.AdminTools.Core.Models;
using KTYSoft.AdminTools.ViewModels;

namespace KTYSoft.AdminTools.Infrastructure;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is not true;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Risk seviyesine göre renk: Safe=Success, Warning=Warning, Dangerous=Error.
/// </summary>
public sealed class RiskToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var app = Application.Current;
        return value switch
        {
            CommandRisk.Safe => app.TryFindResource("Brush.Success"),
            CommandRisk.Warning => app.TryFindResource("Brush.Warning"),
            CommandRisk.Dangerous => app.TryFindResource("Brush.Error"),
            _ => app.TryFindResource("Brush.TextSecondary")
        } ?? Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class RiskToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var key = value switch
        {
            CommandRisk.Safe => "Common.RiskSafe",
            CommandRisk.Warning => "Common.RiskWarning",
            CommandRisk.Dangerous => "Common.RiskDangerous",
            _ => "Common.Unknown"
        };
        return Infrastructure.LocalizationService.Instance[key];
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class BoolToAdminTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true
            ? Infrastructure.LocalizationService.Instance["Dash.AdminYes"]
            : Infrastructure.LocalizationService.Instance["Dash.AdminNo"];

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class BoolToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true
            ? (Application.Current.TryFindResource("Brush.Success") ?? Brushes.Green)
            : (Application.Current.TryFindResource("Brush.Warning") ?? Brushes.Orange);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class FavToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true
            ? Infrastructure.LocalizationService.Instance["Lib.RemoveFavorite"]
            : Infrastructure.LocalizationService.Instance["Lib.AddFavorite"];

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class StringEqualsToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var match = parameter?.ToString() ?? string.Empty;
        var app = Application.Current;
        return string.Equals(value?.ToString(), match, StringComparison.OrdinalIgnoreCase)
            ? app.TryFindResource("Brush.Success") ?? Brushes.Green
            : app.TryFindResource("Brush.TextSecondary") ?? Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class SizeToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not long bytes || bytes <= 0)
        {
            return "-";
        }

        string[] units = { "B", "KB", "MB", "GB", "TB" };
        var magnitude = 0;
        double v = bytes;
        while (v >= 1024 && magnitude < units.Length - 1)
        {
            v /= 1024;
            magnitude++;
        }

        return $"{v:0.##} {units[magnitude]}";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class EmptyToDashConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => string.IsNullOrEmpty(value?.ToString()) ? "-" : value;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value;
}

public sealed class BoolToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true
            ? Infrastructure.LocalizationService.Instance["Common.Enabled"]
            : Infrastructure.LocalizationService.Instance["Common.Disabled"];

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class NullToCollapsedConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is null ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class NormalizeTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value?.ToString() ?? string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value;
}

public sealed class OutputKindToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var app = Application.Current;
        var brush = value switch
        {
            OutputKind.Success => app.TryFindResource("Brush.OutputSuccess"),
            OutputKind.Warning => app.TryFindResource("Brush.OutputWarning"),
            OutputKind.Error => app.TryFindResource("Brush.OutputError"),
            _ => app.TryFindResource("Brush.OutputText")
        };
        return brush ?? Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Kategori adını yerelleştirir. Bilinmeyen kategori aynen döner.
/// </summary>
public static class CategoryLocalizer
{
    public static string Localize(string category)
    {
        var loc = LocalizationService.Instance;
        // "System" -> "Cat.System" gibi eşleme
        var translated = loc[$"Cat.{category}"];
        return translated == $"Cat.{category}" ? category : translated;
    }
}

/// <summary>
/// Servis durumu (ServiceControllerStatus) metnini yerelleştirir.
/// </summary>
public sealed class ServiceStatusToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var status = value?.ToString() ?? string.Empty;
        var key = status switch
        {
            "Running" => "Svc.Status.Running",
            "Stopped" => "Svc.Status.Stopped",
            "Paused" => "Svc.Status.Paused",
            "StartPending" => "Svc.Status.StartPending",
            "StopPending" => "Svc.Status.StopPending",
            "ContinuePending" => "Svc.Status.ContinuePending",
            "PausePending" => "Svc.Status.PausePending",
            _ => "Common.Unknown"
        };
        return Infrastructure.LocalizationService.Instance[key];
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Disk sağlık durumu (WMI MSFT_PhysicalDisk / Win32_DiskDrive) metnini yerelleştirir.
/// </summary>
public sealed class DiskHealthToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var status = value?.ToString() ?? string.Empty;
        var key = status switch
        {
            "Healthy" or "OK" or "Sağlıklı" => "Stor.Health.Healthy",
            "Warning" => "Stor.Health.Warning",
            "Error" or "Hata" => "Stor.Health.Error",
            "Degraded" or "Bozulmuş" or "Boşulmuş" => "Stor.Health.Degraded",
            "Pred Fail" or "Öngörülen Hata" => "Stor.Health.Pred Fail",
            "Unhealthy" => "Stor.Health.Unhealthy",
            _ => "Stor.Health.Unknown"
        };
        return Infrastructure.LocalizationService.Instance[key];
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Servis başlatma türünü (ServiceStartMode) yerelleştirir.
/// </summary>
public sealed class StartupTypeToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is "Automatic" or "Manual" or "Disabled" or "Boot" or "System"
            ? LocalizationService.Instance[$"Svc.Startup.{value}"]
            : LocalizationService.Instance["Common.Unknown"];

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Sürücü güvenilirlik sayacının adını yerelleştirir.</summary>
public sealed class ReliabilityNameConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => LocalizationService.Instance[$"Stor.Rel.{value}"];

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Sayı sıfırdan büyükse görünür (boş metin ve listeleri gizlemek için).</summary>
public sealed class PositiveToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is > 0 ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
