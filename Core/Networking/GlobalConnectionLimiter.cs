namespace HyperDL.Core;

/// <summary>
/// Process-wide connection cap shared by all download workers. Waiters are
/// queued without consuming capacity, and lowering or raising the limit takes
/// effect immediately.
/// </summary>
public sealed class GlobalConnectionLimiter
{
    private readonly ConcurrencyGate _gate;

    public GlobalConnectionLimiter(int limit = DownloadEngine.MaximumSegmentCount)
    {
        if (limit is < 1 or > DownloadEngine.MaximumSegmentCount)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        _gate = new ConcurrencyGate(limit);
    }

    public static GlobalConnectionLimiter Shared { get; } = new();

    public int Limit => _gate.Limit;
    public int ActiveCount => _gate.Active;

    public void SetLimit(int limit)
    {
        if (limit is < 1 or > DownloadEngine.MaximumSegmentCount)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        _gate.SetLimit(limit);
    }

    public async ValueTask<IDisposable> AcquireAsync(
        CancellationToken cancellationToken = default) =>
        await _gate.AcquireAsync(cancellationToken).ConfigureAwait(false);
}
