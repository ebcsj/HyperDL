using System.IO;
using HyperDL.Platform;

namespace HyperDL.Tests;

public sealed class UpdateCoordinatorTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        $"HyperDL.UpdateCoordinator-{Guid.NewGuid():N}");

    public UpdateCoordinatorTests()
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
    public void Decline_DeletesInstallerAndNeverLaunches()
    {
        var path = CreateInstaller();
        var launches = 0;
        var coordinator = CreateCoordinator("expected", _ => launches++);

        Assert.True(coordinator.Prepare(new DownloadedUpdate(path, "expected", "expected", true)));
        coordinator.Decline();

        Assert.Equal(0, launches);
        Assert.False(File.Exists(path));
        Assert.Equal(UpdateFlowState.Declined, coordinator.State);
        Assert.Null(coordinator.ReadyUpdate);
    }

    [Fact]
    public async Task InstallAsync_RejectsChangedHashWithoutLaunching()
    {
        var path = CreateInstaller();
        var launches = 0;
        var coordinator = CreateCoordinator("different", _ => launches++);
        Assert.True(coordinator.Prepare(new DownloadedUpdate(path, "expected", "expected", true)));

        var installed = await coordinator.InstallAsync();

        Assert.False(installed);
        Assert.Equal(0, launches);
        Assert.False(File.Exists(path));
        Assert.Equal(UpdateFlowState.Failed, coordinator.State);
    }

    [Fact]
    public async Task InstallAsync_LaunchesOnlyAfterReVerification()
    {
        var path = CreateInstaller();
        string? launchedPath = null;
        var coordinator = CreateCoordinator("expected", value => launchedPath = value);
        Assert.True(coordinator.Prepare(new DownloadedUpdate(path, "expected", "expected", true)));

        var installed = await coordinator.InstallAsync();

        Assert.True(installed);
        Assert.Equal(path, launchedPath);
        Assert.Equal(UpdateFlowState.Installing, coordinator.State);
        Assert.Null(coordinator.ReadyUpdate);
    }

    [Fact]
    public void Prepare_RejectsUnverifiedDownload()
    {
        var path = CreateInstaller();
        var coordinator = CreateCoordinator("expected", _ => { });

        Assert.False(coordinator.Prepare(new DownloadedUpdate(path, "expected", "actual", false)));
        Assert.Null(coordinator.ReadyUpdate);
    }

    private UpdateCoordinator CreateCoordinator(
        string hash,
        Action<string> launch) =>
        new((_, _) => Task.FromResult(hash), launch);

    private string CreateInstaller()
    {
        var path = Path.Combine(_directory, "HyperDL_Setup.exe");
        File.WriteAllText(path, "fake installer");
        return path;
    }
}
