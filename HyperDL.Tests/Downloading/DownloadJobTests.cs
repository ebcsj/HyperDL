using System.Net;
using HyperDL.Core;

namespace HyperDL.Tests;

public sealed class DownloadJobTests
{
    [Fact]
    public void SetError_RaisesStatusAndActionStateNotifications()
    {
        var job = CreateJob();
        var changed = new List<string>();
        job.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is { } name)
            {
                changed.Add(name);
            }
        };

        job.SetError(new InvalidDataException("bad response"), DownloadSessionStatus.Failed);

        Assert.Equal(DownloadSessionStatus.Failed, job.Status);
        Assert.Equal(DownloadErrorKind.InvalidData, job.ErrorKind);
        Assert.Contains(nameof(DownloadJob.Status), changed);
        Assert.Contains(nameof(DownloadJob.StatusText), changed);
        Assert.Contains(nameof(DownloadJob.CanPause), changed);
        Assert.Contains(nameof(DownloadJob.CanResume), changed);
        Assert.False(job.CanResume);
        Assert.True(job.CanRetry);
    }

    [Fact]
    public void TerminalStatus_ClearsActiveConnections()
    {
        var job = CreateJob();
        job.UpdateProgress(new DownloadProgress(
            "a.bin", 10, 100, 5, 10, 1, null, 2));
        Assert.Equal(2, job.ActiveConnections);

        job.SetStatus(DownloadSessionStatus.Failed);

        Assert.Equal(0, job.ActiveConnections);
    }

    [Fact]
    public void CanPause_IsFalseForSingleConnectionFallback()
    {
        var job = CreateJob();
        Assert.True(job.CanPause);

        job.SetStatus(DownloadSessionStatus.Downloading);

        Assert.False(job.CanPause);
    }

    [Fact]
    public void CanResume_AllowsAQueuedJobPausedBeforeAProbe()
    {
        var job = CreateJob();

        job.SetStatus(DownloadSessionStatus.Paused);

        Assert.True(job.CanResume);
        Assert.Null(job.Session);
    }

    private static DownloadJob CreateJob() =>
        new(
            new DownloadMetadata(
                new Uri("https://unit.test/a.bin"),
                HttpStatusCode.PartialContent,
                "a.bin",
                null,
                100,
                null,
                null,
                true,
                ByteRangeSupport.Supported),
            session: null,
            requestedConnections: 0,
            BufferMode.Auto);
}
