using RDC_API.Application.Wfed.Batch;

namespace RDC_API.Infrastructure.Development;

public sealed class DevLocalWfedQueuedDepositRepository : IWfedQueuedDepositRepository
{
    private readonly LocalDepositJsonStore _store;

    public DevLocalWfedQueuedDepositRepository(LocalDepositJsonStore store) => _store = store;

    /// <inheritdoc />
    public Task<IReadOnlyList<WfedQueuedDepositDetail>> GetQueuedForBankingDayAsync(
        DateOnly bankingDate,
        CancellationToken cancellationToken) =>
        _store.GetQueuedForBankingDayAsync(bankingDate, cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<WfedQueuedDepositDetail>> GetDetailsByIdsAsync(
        IReadOnlyList<long> rdcCheckDepositIds,
        CancellationToken cancellationToken) =>
        _store.GetDetailsByIdsAsync(rdcCheckDepositIds, cancellationToken);
}
