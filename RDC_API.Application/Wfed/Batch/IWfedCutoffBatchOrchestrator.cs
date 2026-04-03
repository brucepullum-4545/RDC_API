using Ardalis.Result;

namespace RDC_API.Application.Wfed.Batch;

/// <summary>
/// Coordinates queued deposit selection, lifecycle, file build, byte-level preflight validation, transmission, and persistence.
/// </summary>
public interface IWfedCutoffBatchOrchestrator
{
    Task<Result<WfedCutoffBatchResult>> RunAsync(WfedCutoffRequest request, CancellationToken cancellationToken);
}
