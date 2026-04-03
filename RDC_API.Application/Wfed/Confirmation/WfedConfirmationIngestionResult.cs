namespace RDC_API.Application.Wfed.Confirmation;

/// <summary>
/// Summary of a confirmation file parse and applied status updates.
/// </summary>
public sealed record WfedConfirmationIngestionResult(
    int RecordsProcessed,
    string Message);
