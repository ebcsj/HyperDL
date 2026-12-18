using HyperDL.Platform;

namespace HyperDL.Tests;

public sealed class ProtocolRegistrationTests
{
    [Theory]
    [InlineData("abcdefghijklmnopabcdefghijklmnop", true)]
    [InlineData("ABCDEFGHIJKLMNOPABCDEFGHIJKLMNOP", true)]
    [InlineData("abcdefghijklmnopabcdefghijklmno", false)]
    [InlineData("abcdefghijklmnopabcdefghijklmnopq", false)]
    [InlineData("abcdefghijklmnopabcdefghijklmno0", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidExtensionId_AcceptsOnlyChromiumIds(string? value, bool expected)
    {
        Assert.Equal(expected, ProtocolRegistration.IsValidExtensionId(value));
    }
}
