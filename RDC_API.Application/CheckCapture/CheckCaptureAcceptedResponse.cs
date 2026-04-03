namespace RDC_API.Application.CheckCapture;

/// <summary>
/// Returned when capture payload passes validation and is accepted for downstream WFED processing.
/// </summary>
public sealed record CheckCaptureAcceptedResponse(long RdcCheckDepositId, Guid SubmissionGuid);
