using HyperDL.Core;

namespace HyperDL.Tests;

public class ThemeManagerTests
{
    [Fact]
    public void IsDark_RespectsExplicitLightAndDarkModes()
    {
        Assert.False(ThemeManager.IsDark(ThemeMode.Light));
        Assert.True(ThemeManager.IsDark(ThemeMode.Dark));
    }

    [Fact]
    public void IsDark_SystemModeMatchesIsSystemDark()
    {
        Assert.Equal(ThemeManager.IsSystemDark(), ThemeManager.IsDark(ThemeMode.System));
    }
}
