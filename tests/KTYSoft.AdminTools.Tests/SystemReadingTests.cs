using KTYSoft.AdminTools.Core.Diagnostics;
using KTYSoft.AdminTools.Core.SystemInformation;
using KTYSoft.AdminTools.Core.Users;

namespace KTYSoft.AdminTools.Tests;

/// <summary>Testin çalıştığı makineden salt okunur bilgi alan testler.</summary>
public sealed class SystemReadingTests
{
    [Theory]
    [InlineData("Windows 10 Pro", "26100", "Windows 11 Pro")]
    [InlineData("Windows 10 Pro", "19045", "Windows 10 Pro")]
    [InlineData("Windows Server 2025", "26100", "Windows Server 2025")]
    public void FixProductName_UsesBuildNumber(string product, string build, string expected)
    {
        Assert.Equal(expected, SystemInfoService.FixProductName(product, build));
    }

    [Fact]
    public void GetProcesses_KeepsUnreadableProcessesAndFillsOwnDetails()
    {
        var items = ProcessService.GetProcesses();

        // System süreci (PID 4) yolu okunamasa da listede kalır.
        Assert.Contains(items, p => p.Pid == 4);
        var own = items.Single(p => p.Pid == Environment.ProcessId);
        Assert.True(File.Exists(own.Path));
        Assert.EndsWith(Environment.UserName, own.User, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(own.Cpu);
    }

    [Fact]
    public void Kill_RefusesCriticalAndMismatchedProcesses()
    {
        Assert.Equal(KillResult.Protected, ProcessService.Kill(4, "System"));
        Assert.Equal(KillResult.NotFound, ProcessService.Kill(Environment.ProcessId, "baska-bir-ad"));
    }

    [Fact]
    public void UsersAndGroups_AreRead()
    {
        Assert.NotEmpty(LocalUsersService.GetUsers());

        var groups = LocalUsersService.GetGroups();
        Assert.NotEmpty(groups);
        // Boşluklu "NT AUTHORITY\..." adı ikiye bölünmez.
        Assert.DoesNotContain(groups.SelectMany(g => g.Members), m => m is "NT" or "AUTHORITY");
    }
}
