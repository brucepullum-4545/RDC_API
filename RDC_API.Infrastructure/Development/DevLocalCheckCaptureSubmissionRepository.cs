using Ardalis.Result;
using RDC_API.Application.CheckCapture;

namespace RDC_API.Infrastructure.Development;

public sealed class DevLocalCheckCaptureSubmissionRepository : ICheckCaptureSubmissionRepository
{
    private readonly LocalDepositJsonStore _store;

    public DevLocalCheckCaptureSubmissionRepository(LocalDepositJsonStore store) => _store = store;

    /// <inheritdoc />
    public Task<Result> PrecheckActiveMicrDuplicateAsync(MicrCaptureData micr, CancellationToken cancellationToken) =>
        _store.PrecheckActiveMicrDuplicateAsync(micr, cancellationToken);

    /// <inheritdoc />
    public Task<Result> PrecheckActiveImageDuplicateAsync(
        string imageFingerprintSha256Hex,
        CancellationToken cancellationToken) =>
        _store.PrecheckActiveImageDuplicateAsync(imageFingerprintSha256Hex, cancellationToken);

    /// <inheritdoc />
    public Task<Result<(long RdcCheckDepositId, Guid SubmissionGuid)>> TryEnqueueAsync(
        CheckCapturePayload payload,
        Guid submissionGuid,
        string imageFingerprintSha256Hex,
        string resolvedCreditAccountDigits,
        StoredCheckImagePaths storedImagePaths,
        DateOnly bankingDate,
        CancellationToken cancellationToken) =>
        _store.TryEnqueueAsync(
            payload,
            submissionGuid,
            imageFingerprintSha256Hex,
            resolvedCreditAccountDigits,
            storedImagePaths,
            bankingDate,
            cancellationToken);
}
