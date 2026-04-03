namespace RDC_API.Application.Wfed.Transmission;

/// <summary>
/// Transmission acknowledgment; correlate with bank confirmation (Appendix C) per WF spec.
/// </summary>
public sealed record WfedTransmissionResult(
    string RemoteFileName,
    string? CorrelationId,
    DateTimeOffset CompletedAtUtc);
