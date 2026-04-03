namespace RDC_API.Application.Wfed.Batch;

/// <summary>Thread-safe last-run snapshot for scheduled and manual cutoff invocations.</summary>
public interface IWfedCutoffScheduleState
{
    WfedCutoffLastRunInfo? LastRun { get; }

    void RecordRunStarted(string trigger, DateOnly bankingDate);

    void RecordRunCompleted(bool success, string? summary);
}
