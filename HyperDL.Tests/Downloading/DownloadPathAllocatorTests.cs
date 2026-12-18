using System.IO;
using HyperDL.Core;

namespace HyperDL.Tests;

public sealed class DownloadPathAllocatorTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        $"HyperDL.PathAllocator-{Guid.NewGuid():N}");

    public DownloadPathAllocatorTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Reserve_AssignsDistinctPathsToConcurrentSameNameJobs()
    {
        var allocator = new DownloadPathAllocator();

        var first = allocator.Reserve(_directory, "movie.mp4");
        var second = allocator.Reserve(_directory, "movie.mp4");
        var third = allocator.Reserve(_directory, "movie.mp4");

        Assert.Equal(Path.Combine(_directory, "movie.mp4"), first);
        Assert.Equal(Path.Combine(_directory, "movie (1).mp4"), second);
        Assert.Equal(Path.Combine(_directory, "movie (2).mp4"), third);
    }

    [Fact]
    public void Release_AllowsAnUnusedPathToBeReservedAgain()
    {
        var allocator = new DownloadPathAllocator();

        var first = allocator.Reserve(_directory, "archive.zip");
        allocator.Release(first);
        var second = allocator.Reserve(_directory, "archive.zip");

        Assert.Equal(first, second);
    }

    [Fact]
    public void Reserve_SkipsExistingFinalAndPartFiles()
    {
        File.WriteAllText(Path.Combine(_directory, "a.bin"), "existing");
        File.WriteAllText(Path.Combine(_directory, "a (1).bin.part"), "partial");
        var allocator = new DownloadPathAllocator();

        var path = allocator.Reserve(_directory, "a.bin");

        Assert.Equal(Path.Combine(_directory, "a (2).bin"), path);
    }
}
