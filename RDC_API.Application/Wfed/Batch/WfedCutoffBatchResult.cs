namespace RDC_API.Application.Wfed.Batch;

/// <summary>
/// Outcome of a cutoff run; extend with remote file ids and hashes when the bank confirms transmission.
/// </summary>
public sealed record WfedCutoffBatchResult(
    Guid BatchCorrelationId,
    IReadOnlyList<string> OutboundFileNames,
    int QueuedItemCount,
    string Message);
