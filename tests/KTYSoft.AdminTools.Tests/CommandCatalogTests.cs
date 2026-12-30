using KTYSoft.AdminTools.Core.Data;
using KTYSoft.AdminTools.Core.Models;
using KTYSoft.AdminTools.Core.Networking;

namespace KTYSoft.AdminTools.Tests;

public sealed class CommandCatalogTests
{
    private static CommandLibrary Load()
    {
        var library = new CommandLibrary();
        library.LoadEmbedded();
        return library;
    }

    [Fact]
    public void EveryCommand_HasTurkishTextAndUniqueId()
    {
        var commands = Load().Commands;

        Assert.All(commands, c => Assert.False(string.IsNullOrWhiteSpace(c.NameTr), c.Id));
        Assert.All(commands, c => Assert.False(string.IsNullOrWhiteSpace(c.DescriptionTr), c.Id));
        Assert.Equal(commands.Count, commands.Select(c => c.Id).Distinct().Count());
    }

    [Theory]
    [InlineData("rep-sfc")]
    [InlineData("rep-dism-scan")]
    [InlineData("rep-dism-restore")]
    public void LongRepairs_AreNotKilledByDefaultTimeout(string id)
    {
        Assert.True(Load().Commands.Single(c => c.Id == id).TimeoutSeconds >= 3600);
    }

    [Theory]
    [InlineData("net-ping")]
    [InlineData("net-nslookup")]
    [InlineData("ps-resolve-dns")]
    public void HostCommands_InsertHostAndRejectUnsafeInput(string id)
    {
        var command = Load().Commands.Single(c => c.Id == id);

        Assert.True(command.RequiresHost);
        Assert.Contains("example.com", command.BuildCommand(" example.com "));
        Assert.Throws<ArgumentException>(() => command.BuildCommand("a & calc"));
        Assert.Throws<ArgumentException>(() => command.BuildCommand("x'; calc; '"));
        Assert.Throws<ArgumentException>(() => command.BuildCommand(null));
    }

    [Fact]
    public void Search_FindsTurkishAndEnglishText()
    {
        var library = Load();

        Assert.Contains(library.Search("Parçalanma"), c => c.Id == "stor-defrag");
        Assert.Contains(library.Search("fragmentation"), c => c.Id == "stor-defrag");
    }

    [Theory]
    [InlineData("example.com", true)]
    [InlineData("192.168.1.1", true)]
    [InlineData("fe80::1", true)]
    [InlineData("::1", true)]
    [InlineData("", false)]
    [InlineData("-t", false)]
    [InlineData("/?", false)]
    [InlineData("%PATH%", false)]
    [InlineData("a^b", false)]
    [InlineData("a b", false)]
    public void IsValidHost_RejectsOptionsAndShellCharacters(string host, bool expected)
    {
        Assert.Equal(expected, NetworkHelpers.IsValidHost(host));
    }
}
