using KTYSoft.AdminTools.Core.Data;
using KTYSoft.AdminTools.Core.Models;

namespace KTYSoft.AdminTools.Tests;

/// <summary>
/// Geçmişte yaşanan "Komut kütüphanesi yüklenemedi" çökmesinin gerileme testleri:
/// commands.json küçük harf enum değerleri ("cmd", "powershell", "safe") kullanır.
/// </summary>
public sealed class CommandLibraryTests
{
    [Fact]
    public void LoadEmbedded_LoadsCommandsWithoutThrowing()
    {
        var lib = new CommandLibrary();

        var ex = Record.Exception(() => lib.LoadEmbedded());

        Assert.Null(ex);
        Assert.True(lib.IsLoaded);
        Assert.NotEmpty(lib.Commands);
    }

    [Theory]
    [InlineData("cmd", "safe", CommandShell.Cmd, CommandRisk.Safe)]
    [InlineData("powershell", "warning", CommandShell.PowerShell, CommandRisk.Warning)]
    [InlineData("Cmd", "Safe", CommandShell.Cmd, CommandRisk.Safe)]
    public void LoadJson_LowercaseEnums_ParseCorrectly(
        string shell, string risk, CommandShell expectedShell, CommandRisk expectedRisk)
    {
        var lib = new CommandLibrary();
        var json = "[{\"id\":\"t\",\"name\":\"t\",\"command\":\"echo\",\"shell\":\""
            + shell + "\",\"risk\":\"" + risk + "\"}]";

        lib.LoadJson(json);

        var cmd = Assert.Single(lib.Commands);
        Assert.Equal(expectedShell, cmd.Shell);
        Assert.Equal(expectedRisk, cmd.Risk);
    }

    [Fact]
    public void LoadJson_MissingId_AssignsDefaultId()
    {
        var lib = new CommandLibrary();
        lib.LoadJson("[{\"name\":\"t\",\"command\":\"echo\",\"shell\":\"cmd\",\"risk\":\"safe\"}]");

        Assert.Equal("cmd-0", lib.Commands[0].Id);
    }
}
