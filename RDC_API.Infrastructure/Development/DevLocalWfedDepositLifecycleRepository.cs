using Ardalis.Result;
using RDC_API.Application.Wfed.Batch;

namespace RDC_API.Infrastructure.Development;

public sealed class DevLocalWfedDepositLifecycleRepository : IWfedDepositLifecycleRepository
{
    private readonly LocalDepositJsonStore _store;

    public DevLocalWfedDepositLifecycleRepository(LocalDepositJsonStore store) => _store = store;

    /// <inheritdoc />
    public Task<Result> TransitionToProcessingAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        Guid batchCorrelationId,
        CancellationToken cancellationToken) =>
        _store.TransitionToProcessingAsync(rdcCheckDepositIds, batchCorrelationId, cancellationToken);

    /// <inheritdoc />
    public Task<Result> TransitionToDepositedAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        CancellationToken cancellationToken) =>
        _store.TransitionToDepositedAsync(rdcCheckDepositIds, cancellationToken);

    /// <inheritdoc />
    public Task<Result> RevertToQueuedAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        CancellationToken cancellationToken) =>
        _store.RevertToQueuedAsync(rdcCheckDepositIds, cancellationToken);
}
