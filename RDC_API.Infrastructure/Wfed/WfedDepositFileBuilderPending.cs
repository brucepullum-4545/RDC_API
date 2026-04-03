using Ardalis.Result;
using RDC_API.Application.Wfed.Batch;
using RDC_API.Application.Wfed.Building;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>
/// Interim implementation: loads batch rows and validates ids. Full production output requires completing
/// <see cref="IWfedDepositFileBuilder"/> with WFED Reference Guide 80-byte records and type 52 image embedding.
/// </summary>
public sealed class WfedDepositFileBuilderPending : IWfedDepositFileBuilder
{
    private readonly IWfedQueuedDepositRepository _queuedDeposits;

    public WfedDepositFileBuilderPending(IWfedQueuedDepositRepository queuedDeposits) =>
        _queuedDeposits = queuedDeposits;

    /// <inheritdoc />
    public async Task<Result<WfedDepositFileBuildResult>> BuildAsync(
        WfedDepositFileBuildRequest request,
        CancellationToken cancellationToken)
    {
        var details = await _queuedDeposits.GetDetailsByIdsAsync(request.RdcCheckDepositIds, cancellationToken);
        if (details.Count != request.RdcCheckDepositIds.Count)
        {
            return Result<WfedDepositFileBuildResult>.Error(
                "One or more RdcCheckDeposit rows were not found for the requested batch.");
        }

        _ = details;
        return Result<WfedDepositFileBuildResult>.Error(
            "WFED deposit file serialization is not yet complete; implement IWfedDepositFileBuilder per Wells Fargo file specifications.");
    }
}
