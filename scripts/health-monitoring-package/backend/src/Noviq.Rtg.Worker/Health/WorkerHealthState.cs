namespace Noviq.Rtg.Worker.Health;

public sealed class WorkerHealthState
{
    private readonly object _sync = new();

    private string _status = "starting";
    private DateTimeOffset _startedAtUtc =
        DateTimeOffset.UtcNow;
    private DateTimeOffset? _lastHeartbeatUtc;
    private string? _lastError;

    public WorkerHealthSnapshot Snapshot()
    {
        lock (_sync)
        {
            return new WorkerHealthSnapshot(
                _status,
                _startedAtUtc,
                _lastHeartbeatUtc,
                _lastError);
        }
    }

    public void MarkRunning()
    {
        lock (_sync)
        {
            _status = "running";
            _lastHeartbeatUtc =
                DateTimeOffset.UtcNow;
            _lastError = null;
        }
    }

    public void RecordHeartbeat()
    {
        lock (_sync)
        {
            _lastHeartbeatUtc =
                DateTimeOffset.UtcNow;
        }
    }

    public void MarkStopping()
    {
        lock (_sync)
        {
            _status = "stopping";
        }
    }

    public void MarkStopped()
    {
        lock (_sync)
        {
            _status = "stopped";
        }
    }

    public void MarkFailed(
        Exception exception)
    {
        lock (_sync)
        {
            _status = "failed";
            _lastError = exception.Message;
        }
    }
}

public sealed record WorkerHealthSnapshot(
    string Status,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? LastHeartbeatUtc,
    string? LastError);
