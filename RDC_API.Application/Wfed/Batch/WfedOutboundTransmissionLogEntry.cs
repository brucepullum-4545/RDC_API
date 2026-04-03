namespace RDC_API.Application.Wfed.Batch;

/// <summary>Audit row for a transmitted deposit file (no MICR or account numbers).</summary>
public sealed record WfedOutboundTransmissionLogEntry(
    Guid BatchCorrelationId,
    DateOnly BankingDate,
    string FileName,
    long ApproximateSizeBytes,
    DateTimeOffset CompletedAtUtc,
    bool Success);
