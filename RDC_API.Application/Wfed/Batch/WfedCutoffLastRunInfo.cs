namespace RDC_API.Application.Wfed.Batch;

/// <summary>Observability for the last WFED cutoff execution (scheduled or manual).</summary>
public sealed record WfedCutoffLastRunInfo(
    DateTimeOffset StartedUtc,
    DateTimeOffset? CompletedUtc,
    DateOnly BankingDate,
    bool? Succeeded,
    string? Summary,
    string Trigger);
