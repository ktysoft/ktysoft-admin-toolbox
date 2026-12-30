using KTYSoft.AdminTools.Core.Models;
using KTYSoft.AdminTools.Core.Settings;
using KTYSoft.AdminTools.ViewModels;

namespace KTYSoft.AdminTools.Tests;

/// <summary>Favori, geçmiş, ayar ve kütüphane ekranı testleri; hepsi geçici klasörde çalışır.</summary>
public sealed class PersistenceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "admintoolbox-test-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void FavoritesAndHistory_SurviveRestart()
    {
        var state = new UserStateService(_directory);
        Assert.True(state.ToggleFavorite("a"));
        state.AddHistory(new HistoryEntry { Command = "eski" });
        state.AddHistory(new HistoryEntry { Command = "yeni" });

        var reloaded = new UserStateService(_directory);

        Assert.True(reloaded.IsFavorite("a"));
        Assert.Equal(new[] { "yeni", "eski" }, reloaded.History.Select(h => h.Command));
        Assert.False(reloaded.ToggleFavorite("a"));
    }

    [Fact]
    public void History_IsLimited()
    {
        var state = new UserStateService(_directory);
        for (var i = 0; i < 305; i++)
        {
            state.AddHistory(new HistoryEntry { Command = i.ToString() });
        }

        Assert.Equal(300, state.History.Count);
        Assert.Equal("304", state.History[0].Command);
    }

    [Fact]
    public void CorruptUserData_DoesNotThrow()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "userdata.json"), "{ bozuk");

        Assert.Empty(new UserStateService(_directory).History);
    }

    [Fact]
    public void Settings_SurviveRestart()
    {
        var service = new SettingsService(_directory);
        var settings = service.Load();
        settings.Theme = "Dark";
        settings.Language = "en";
        service.Save(settings);

        var reloaded = new SettingsService(_directory).Load();

        Assert.Equal("Dark", reloaded.Theme);
        Assert.Equal("en", reloaded.Language);
    }

    [Fact]
    public void CommandLibraryViewModel_OutputFilterAndFavorites()
    {
        App.UserState = new UserStateService(_directory);
        App.Commands.LoadEmbedded();
        var vm = new CommandLibraryViewModel();

        // Seçim yokken favori düğmesi çökmez.
        vm.ToggleFavoriteCommand.Execute(null);

        vm.SelectedCommand = vm.Commands[0];
        vm.ToggleFavoriteCommand.Execute(null);
        Assert.True(vm.SelectedCommand!.IsFavorite);

        // Filtre açıkken gelen satır, filtre kalkınca kaybolmaz.
        vm.OutputSearchText = "yok";
        vm.AppendOutput("satır", OutputKind.Information);
        Assert.Empty(vm.Output);
        vm.OutputSearchText = string.Empty;
        Assert.Single(vm.Output);

        vm.SearchText = "ipconfig";
        vm.ShowCommand("net-ping");
        Assert.Equal("net-ping", vm.SelectedCommand?.Definition.Id);
    }
}
