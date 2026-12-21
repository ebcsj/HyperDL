using System.IO;
using HyperDL.Core;

namespace HyperDL.Platform;

public enum UpdateFlowState
{
    Idle,
    Ready,
    Installing,
    Declined,
    Failed
}

/// <summary>
/// Owns the consent boundary for an already-downloaded update. A downloaded
/// installer is only launched by <see cref="InstallAsync"/>, which requires an
/// explicit user decision in the UI. Closing the application never launches a
/// pending installer.
/// </summary>
public sealed class UpdateCoordinator
{
    private readonly Func<string, CancellationToken, Task<string>> _computeHash;
    private readonly Action<string> _launch;
    private readonly Action<string>? _log;
    private readonly object _sync = new();
    private DownloadedUpdate? _ready;
    private UpdateFlowState _state = UpdateFlowState.Idle;

    public UpdateCoordinator(
        Func<string, CancellationToken, Task<string>> computeHash,
        Action<string> launch,
        Action<string>? log = null)
    {
        _computeHash = computeHash ?? throw new ArgumentNullException(nameof(computeHash));
        _launch = launch ?? throw new ArgumentNullException(nameof(launch));
        _log = log;
    }

    public UpdateFlowState State
    {
        get
        {
            lock (_sync)
            {
                return _state;
            }
        }
    }

    public DownloadedUpdate? ReadyUpdate
    {
        get
        {
            lock (_sync)
            {
                return _ready;
            }
        }
    }

    /// <summary>
    /// Marks a downloaded, checksum-verified installer as ready for an explicit
    /// install decision. Returns false when the download was not verified.
    /// </summary>
    public bool Prepare(DownloadedUpdate? update)
    {
        if (update is null || !update.Verified || !File.Exists(update.InstallerPath))
        {
            return false;
        }

        lock (_sync)
        {
            _ready = update;
            _state = UpdateFlowState.Ready;
        }

        return true;
    }

    /// <summary>
    /// Re-verifies the installer immediately before execution, then launches it.
    /// Returns false without launching when verification fails or the process
    /// cannot be started.
    /// </summary>
    public async Task<bool> InstallAsync(CancellationToken cancellationToken = default)
    {
        DownloadedUpdate? update;
        lock (_sync)
        {
            if (_state != UpdateFlowState.Ready || _ready is null)
            {
                return false;
            }

            // Claim the flow up front: a concurrent Decline()/Prepare() must
            // not swap or delete the installer during re-verification.
            update = _ready;
            _state = UpdateFlowState.Installing;
        }

        try
        {
            if (!File.Exists(update.InstallerPath))
            {
                return Fail("The downloaded installer no longer exists.", update);
            }

            var actual = await _computeHash(update.InstallerPath, cancellationToken)
                .ConfigureAwait(false);
            lock (_sync)
            {
                if (!ReferenceEquals(_ready, update))
                {
                    return false;
                }
            }

            if (!string.Equals(actual, update.ExpectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                DeleteInstaller(update.InstallerPath);
                return Fail("The downloaded installer failed checksum verification.", update);
            }

            // Hold the lock across the consent re-check and the launch itself:
            // a concurrent Decline()/Cancel() between the check and the launch
            // would delete the installer and record the decision, yet the
            // installer would still be started below.
            lock (_sync)
            {
                if (!ReferenceEquals(_ready, update))
                {
                    return false;
                }

                _launch(update.InstallerPath);
                _ready = null;
            }

            return true;
        }
        catch (OperationCanceledException)
        {
            lock (_sync)
            {
                if (ReferenceEquals(_ready, update) && _state == UpdateFlowState.Installing)
                {
                    _ready = null;
                    _state = UpdateFlowState.Idle;
                }
            }

            return false;
        }
        catch (Exception exception)
        {
            _log?.Invoke($"Update installer launch failed: {exception.GetType().Name}");
            return Fail("The installer could not be started.", update);
        }
    }

    /// <summary>
    /// The user declined this update. The installer is deleted and can never be
    /// launched later by this process.
    /// </summary>
    public void Decline()
    {
        DownloadedUpdate? update;
        lock (_sync)
        {
            update = _ready;
            _ready = null;
            _state = UpdateFlowState.Declined;
        }

        if (update is not null)
        {
            DeleteInstaller(update.InstallerPath);
        }
    }

    /// <summary>
    /// Cancels an in-progress update flow, for example while the window closes.
    /// </summary>
    public void Cancel()
    {
        DownloadedUpdate? update;
        lock (_sync)
        {
            update = _ready;
            _ready = null;
            _state = UpdateFlowState.Idle;
        }

        if (update is not null)
        {
            DeleteInstaller(update.InstallerPath);
        }
    }

    /// <summary>
    /// Marks the flow failed, but only when <paramref name="update"/> is still
    /// the pending one. A stale failure (update A failing after Prepare() has
    /// already swapped in update B) must not destroy B's Ready state.
    /// </summary>
    private bool Fail(string message, DownloadedUpdate? update)
    {
        _log?.Invoke(message);
        lock (_sync)
        {
            if (ReferenceEquals(_ready, update))
            {
                _ready = null;
                _state = UpdateFlowState.Failed;
            }
        }

        return false;
    }

    private static void DeleteInstaller(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best effort cleanup of a transient installer.
        }
    }
}
