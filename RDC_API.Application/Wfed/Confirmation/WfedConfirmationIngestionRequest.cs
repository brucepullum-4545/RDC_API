namespace RDC_API.Application.Wfed.Confirmation;

/// <summary>
/// Inbound confirmation artifact (Appendix C layouts — distinct from deposit file records).
/// </summary>
public sealed record WfedConfirmationIngestionRequest(
    string FileName,
    Stream Content,
    bool FromProductionFeed);
