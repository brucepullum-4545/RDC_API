namespace RDC_API.Application.Wfed.Transmission;

/// <summary>
/// Outbound upload (e.g. SAFE) — paths and environment come from WF implementation worksheet.
/// </summary>
public sealed record WfedTransmissionRequest(
    Guid BatchCorrelationId,
    IReadOnlyList<string> LocalFilePaths,
    bool UseProductionEndpoint);
