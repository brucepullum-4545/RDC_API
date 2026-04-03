using Ardalis.Result;

namespace RDC_API.Application.CheckCapture;

/// <summary>
/// Persists accepted check captures and enforces duplicate rules against stored rows (MICR + image fingerprint).
/// MICR duplicate key is <strong>system-wide</strong> (routing + check number + amount), not scoped to <c>SiteID</c>, so the same physical check cannot be deposited twice at different properties while still active.
/// </summary>
public interface ICheckCaptureSubmissionRepository
{
    /// <summary>
    /// Read-only precheck: active MICR duplicate (no image I/O). Call after MICR validation, before expensive work.
    /// </summary>
    Task<Result> PrecheckActiveMicrDuplicateAsync(MicrCaptureData micr, CancellationToken cancellationToken);

    /// <summary>
    /// Read-only precheck: active image fingerprint duplicate. Call after normalized TIFF fingerprint is known, before writing files.
    /// </summary>
    Task<Result> PrecheckActiveImageDuplicateAsync(
        string imageFingerprintSha256Hex,
        CancellationToken cancellationToken);

    /// <summary>
    /// Inserts into <c>dbo.RdcCheckDeposit</c> with <c>StatusTypeID</c> queued (1) after verifying no active duplicate MICR key or image fingerprint.
    /// TIFFs are already stored on the file server; <paramref name="storedImagePaths"/> must match <paramref name="submissionGuid"/>.
    /// </summary>
    Task<Result<(long RdcCheckDepositId, Guid SubmissionGuid)>> TryEnqueueAsync(
        CheckCapturePayload payload,
        Guid submissionGuid,
        string imageFingerprintSha256Hex,
        string resolvedCreditAccountDigits,
        StoredCheckImagePaths storedImagePaths,
        DateOnly bankingDate,
        CancellationToken cancellationToken);
}
