using System.Net;
using HyperDL.Core;

namespace HyperDL.Tests;

public sealed class RetryPolicyTests
{
    [Fact]
    public void IsTransient_RetriesNetworkFailures()
    {
        Assert.True(RetryPolicy.IsTransient(
            new TransientDownloadException("stalled")));
        Assert.True(RetryPolicy.IsTransient(
            new HttpRequestException("server", null, HttpStatusCode.ServiceUnavailable)));
    }

    [Fact]
    public void IsTransient_DoesNotRetryLocalFileFailures()
    {
        Assert.False(RetryPolicy.IsTransient(new IOException("disk write failed")));
        Assert.False(RetryPolicy.IsTransient(
            new LocalFileOperationException("rename failed", new IOException("locked"))));
        Assert.False(RetryPolicy.IsTransient(
            new UnauthorizedAccessException("denied")));
    }

    [Fact]
    public void IsTransient_DoesNotRetryPermanentHttpResponses()
    {
        Assert.False(RetryPolicy.IsTransient(
            new HttpRequestException("missing", null, HttpStatusCode.NotFound)));
        Assert.False(RetryPolicy.IsTransient(
            new HttpRequestException("forbidden", null, HttpStatusCode.Forbidden)));
    }
}
