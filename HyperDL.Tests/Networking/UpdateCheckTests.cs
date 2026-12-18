using HyperDL.Core;

namespace HyperDL.Tests;

public class UpdateCheckTests
{
    [Theory]
    [InlineData("1.2.0", "v1.3.0", true)]
    [InlineData("1.3.0", "v1.3.0", false)]
    [InlineData("1.3.0", "v1.2.0", false)]
    [InlineData("1.2.0", "1.3.0", true)]
    [InlineData("1.2.9", "v1.3.0", true)]
    [InlineData("1.3.0-beta.1", "v1.3.0", true)]
    [InlineData("1.3.0", "v1.3.0-beta.1", false)]
    [InlineData("1.3.0-beta.1", "v1.3.0-beta.2", true)]
    [InlineData("1.4.0+017da1f4f7d3e6542acc00713efed5b494c02d0d", "v1.4.1", true)]
    [InlineData("1.4.1+017da1f4f7d3e6542acc00713efed5b494c02d0d", "v1.4.1", false)]
    [InlineData("1.4.0-beta.2", "v1.4.0-beta.10", true)]
    [InlineData("1.4.0-alpha", "v1.4.0-alpha.1", true)]
    public void IsNewerVersion_ComparesSemanticVersions(
        string current,
        string latest,
        bool expected)
    {
        Assert.Equal(expected, UpdateCheck.IsNewerVersion(current, latest));
    }

    [Theory]
    [InlineData(null, "v9.9.9")]
    [InlineData("1.2.0", null)]
    [InlineData("1.2.0", "garbage")]
    [InlineData("1.2.0", "v1.2")]
    [InlineData("1.4.0", "v1.4.1-")]
    [InlineData("", "v9.9.9")]
    public void IsNewerVersion_IgnoresUnparseableInput(string? current, string? latest)
    {
        Assert.False(UpdateCheck.IsNewerVersion(current, latest));
    }
}
