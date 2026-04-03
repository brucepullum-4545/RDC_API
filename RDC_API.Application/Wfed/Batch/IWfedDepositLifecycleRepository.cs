using Ardalis.Result;

namespace RDC_API.Application.Wfed.Batch;

/// <summary>
/// Status transitions for <c>dbo.RdcCheckDeposit</c> during cutoff (Queued → Processing → Deposited, or revert on failure).
/// </summary>
public interface IWfedDepositLifecycleRepository
{
    /// <summary>Marks items as in-flight for this batch (e.g. status Processing).</summary>
    Task<Result> TransitionToProcessingAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        Guid batchCorrelationId,
        CancellationToken cancellationToken);

    /// <summary>Marks items as successfully transmitted (e.g. status Deposited).</summary>
    Task<Result> TransitionToDepositedAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        CancellationToken cancellationToken);

    /// <summary>Restores items to Queued after a failed build, validation, or transmission.</summary>
    Task<Result> RevertToQueuedAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        CancellationToken cancellationToken);
}
