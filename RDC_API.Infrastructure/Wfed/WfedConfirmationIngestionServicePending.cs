using Ardalis.Result;
using RDC_API.Application.Wfed.Confirmation;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>
/// Interim implementation until Appendix C confirmation files are parsed and applied to SQL status.
/// </summary>
public sealed class WfedConfirmationIngestionServicePending : IWfedConfirmationIngestionService
{
    /// <inheritdoc />
    public Task<Result<WfedConfirmationIngestionResult>> IngestAsync(
        WfedConfirmationIngestionRequest request,
        CancellationToken cancellationToken)
    {
        _ = request;
        _ = cancellationToken;
        return Task.FromResult(
            Result<WfedConfirmationIngestionResult>.Error(
                "WFED confirmation ingestion is not implemented; parse bank confirmation per Appendix C and update deposit status."));
    }
}
