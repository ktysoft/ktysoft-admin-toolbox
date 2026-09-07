using KTYSoft.AdminTools.Core.WindowsTools;

namespace KTYSoft.AdminTools.Tests;

public sealed class WindowsToolsServiceTests
{
    [Theory]
    [InlineData("compmgmt.msc")]
    [InlineData("devmgmt.msc")]
    [InlineData("diskmgmt.msc")]
    [InlineData("eventvwr.msc")]
    [InlineData("services.msc")]
    [InlineData("taskschd.msc")]
    [InlineData("regedit.exe")]   // Windows dizininde, System32 altında değil
    [InlineData("secpol.msc")]
    [InlineData("msconfig")]      // uzantısız -> .exe eklenmeli
    [InlineData("msinfo32")]
    [InlineData("resmon")]
    [InlineData("perfmon")]
    [InlineData("wf.msc")]
    public void ResolvePath_KnownTool_ReturnsExistingFile(string tool)
    {
        var path = WindowsToolsService.ResolvePath(tool);

        Assert.NotNull(path);
        Assert.True(File.Exists(path), $"Çözümlenen yol mevcut değil: {path}");
    }

    [Fact]
    public void ResolvePath_ToolWithoutExtension_AppendsExe()
    {
        var path = WindowsToolsService.ResolvePath("msconfig");

        Assert.NotNull(path);
        Assert.EndsWith("msconfig.exe", path, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ResolvePath_IsCaseInsensitive()
    {
        Assert.NotNull(WindowsToolsService.ResolvePath("REGEDIT.EXE"));
    }

    [Theory]
    [InlineData("cmd.exe")]
    [InlineData("powershell")]
    [InlineData("..\\..\\evil.exe")]
    [InlineData("")]
    [InlineData("   ")]
    public void ResolvePath_NotInWhitelist_ReturnsNull(string tool)
    {
        Assert.Null(WindowsToolsService.ResolvePath(tool));
    }

    [Fact]
    public void Launch_UnknownTool_FailsGracefully()
    {
        var (ok, error) = WindowsToolsService.Launch("notepad.exe");

        Assert.False(ok);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }
}
