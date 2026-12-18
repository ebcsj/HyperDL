using HyperDL.Platform;

namespace HyperDL.Tests;

public sealed class UpdateInstallerTests
{
    private const string Hash =
        "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    [Fact]
    public void ParseSums_AcceptsTextAndBinaryModeEntries()
    {
        var sums = $"{Hash}  HyperDL_1.4.1_Setup.exe\n" +
                   $"{Hash} *HyperDL_1.4.1_win-x64_portable.zip\n";

        Assert.Equal(Hash, UpdateInstaller.ParseSums(sums, "HyperDL_1.4.1_Setup.exe"));
        Assert.Equal(
            Hash,
            UpdateInstaller.ParseSums(sums, "HyperDL_1.4.1_win-x64_portable.zip"));
    }

    [Fact]
    public void ParseSums_RejectsMalformedHashes()
    {
        var sums = "not-a-hash  HyperDL_1.4.1_Setup.exe\n";

        Assert.Null(UpdateInstaller.ParseSums(sums, "HyperDL_1.4.1_Setup.exe"));
    }

    [Theory]
    [InlineData("https://github.com/ebcsj/HyperDL/releases/download/v1.4.1/a.exe", true)]
    [InlineData("http://github.com/ebcsj/HyperDL/releases/download/v1.4.1/a.exe", false)]
    [InlineData("https://example.com/a.exe", false)]
    [InlineData("file:///C:/a.exe", false)]
    [InlineData(null, false)]
    public void IsTrustedAssetUrl_AllowsOnlyHttpsGitHub(string? url, bool expected)
    {
        Assert.Equal(expected, UpdateInstaller.IsTrustedAssetUrl(url));
    }
}
