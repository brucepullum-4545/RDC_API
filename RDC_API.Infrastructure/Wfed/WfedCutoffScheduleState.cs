using RDC_API.Application.Wfed.Batch;

namespace RDC_API.Infrastructure.Wfed;

/// <inheritdoc />
public sealed class WfedCutoffScheduleState : IWfedCutoffScheduleState
{
    private readonly object _sync = new();
    private DateTimeOffset? _startedUtc;
    private DateTimeOffset? _completedUtc;
    private DateOnly _bankingDate;
    private bool? _succeeded;
    private string? _summary;
    private string _trigger = "";

    /// <inheritdoc />
    public WfedCutoffLastRunInfo? LastRun
    {
        get
        {
            lock (_sync)
            {
                if (_startedUtc is null)
                    return null;

                return new WfedCutoffLastRunInfo(
                    _startedUtc.Value,
                    _completedUtc,
                    _bankingDate,
                    _succeeded,
                    _summary,
                    _trigger);
            }
        }
    }

    /// <inheritdoc />
    public void RecordRunStarted(string trigger, DateOnly bankingDate)
    {
        lock (_sync)
        {
            _trigger = trigger;
            _bankingDate = bankingDate;
            _startedUtc = DateTimeOffset.UtcNow;
            _completedUtc = null;
            _succeeded = null;
            _summary = null;
        }
    }

    /// <inheritdoc />
    public void RecordRunCompleted(bool success, string? summary)
    {
        lock (_sync)
        {
            _completedUtc = DateTimeOffset.UtcNow;
            _succeeded = success;
            _summary = summary;
        }
    }
}
