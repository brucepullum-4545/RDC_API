namespace RDC_API.Application.Wfed.Batch;

/// <summary>
/// Reads queued deposit rows for file building and status transitions (e.g. Queued → Processing).
/// </summary>
public interface IWfedQueuedDepositRepository
{
    /// <summary>Returns items in <c>Queued</c> status for the banking day.</summary>
    Task<IReadOnlyList<WfedQueuedDepositDetail>> GetQueuedForBankingDayAsync(
        DateOnly bankingDate,
        CancellationToken cancellationToken);

    /// <summary>
    /// Reloads rows by id after a status transition (e.g. Queued → Processing) for serializers and image readers.
    /// </summary>
    Task<IReadOnlyList<WfedQueuedDepositDetail>> GetDetailsByIdsAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        CancellationToken cancellationToken);
}
