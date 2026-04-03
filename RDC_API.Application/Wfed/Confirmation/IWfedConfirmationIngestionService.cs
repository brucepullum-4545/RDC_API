using Ardalis.Result;

namespace RDC_API.Application.Wfed.Confirmation;

/// <summary>
/// Parses WF confirmation files and updates deposit/item status in SQL.
/// </summary>
public interface IWfedConfirmationIngestionService
{
    Task<Result<WfedConfirmationIngestionResult>> IngestAsync(
        WfedConfirmationIngestionRequest request,
        CancellationToken cancellationToken);
}
