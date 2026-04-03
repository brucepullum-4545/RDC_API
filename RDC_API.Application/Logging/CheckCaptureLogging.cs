using Microsoft.Extensions.Logging;

namespace RDC_API.Application.Logging;

/// <summary>
/// Safe, non-PII log events for check capture. Never log MICR, routing/account numbers, amounts, images, or employee identifiers.
/// </summary>
public static class CheckCaptureLogging
{
    /// <summary>
    /// Logs successful queueing using only internal surrogate keys (no banking or personal data).
    /// </summary>
    public static void LogQueuedForProcessing(
        ILogger logger,
        long rdcCheckDepositId,
        Guid submissionGuid)
    {
        logger.LogInformation(
            "Check capture queued for processing: RdcCheckDepositId={RdcCheckDepositId} SubmissionGuid={SubmissionGuid}",
            rdcCheckDepositId,
            submissionGuid);
    }
}
