using System.Linq;
using System.Security.Cryptography;
using Ardalis.Result;
using Microsoft.Extensions.Logging;
using RDC_API.Application.Logging;
using RDC_API.Application.Wfed.Banking;
using RDC_API.Application.Wfed.Images;

namespace RDC_API.Application.CheckCapture;

public sealed class CheckCaptureValidationService : ICheckCaptureValidationService
{
    private readonly ICheckCapturePolicy _checkCapturePolicy;
    private readonly IPropertyDepositAccountResolver _accountResolver;
    private readonly ICheckImageFormatValidator _imageValidator;
    private readonly IWfedCheckImageToTiffConverter _tiffConverter;
    private readonly ICheckImageStorage _imageStorage;
    private readonly ICheckCaptureSubmissionRepository _submissionRepository;
    private readonly IWfedBankingDateResolver _bankingDateResolver;
    private readonly ILogger<CheckCaptureValidationService> _logger;

    public CheckCaptureValidationService(
        ICheckCapturePolicy checkCapturePolicy,
        IPropertyDepositAccountResolver accountResolver,
        ICheckImageFormatValidator imageValidator,
        IWfedCheckImageToTiffConverter tiffConverter,
        ICheckImageStorage imageStorage,
        ICheckCaptureSubmissionRepository submissionRepository,
        IWfedBankingDateResolver bankingDateResolver,
        ILogger<CheckCaptureValidationService> logger)
    {
        _checkCapturePolicy = checkCapturePolicy;
        _accountResolver = accountResolver;
        _imageValidator = imageValidator;
        _tiffConverter = tiffConverter;
        _imageStorage = imageStorage;
        _submissionRepository = submissionRepository;
        _bankingDateResolver = bankingDateResolver;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<CheckCaptureAcceptedResponse>> ValidateAndRegisterAsync(
        CheckCapturePayload payload,
        CancellationToken cancellationToken)
    {
        var basic = ValidateBasicPayload(payload);
        if (!basic.IsSuccess)
            return Result<CheckCaptureAcceptedResponse>.Invalid(basic.ValidationErrors);

        var capturePolicy = await _checkCapturePolicy.GetAsync(cancellationToken);
        var micrResult = MicrCaptureValidator.Validate(payload.Micr, capturePolicy.MaxCheckAmount);
        if (!micrResult.IsSuccess)
            return Result<CheckCaptureAcceptedResponse>.Invalid(micrResult.ValidationErrors);

        var micrDup = await _submissionRepository.PrecheckActiveMicrDuplicateAsync(payload.Micr, cancellationToken);
        if (micrDup.Status == ResultStatus.Conflict)
        {
            return Result<CheckCaptureAcceptedResponse>.Conflict(
                micrDup.Errors.Any()
                    ? string.Join("; ", micrDup.Errors)
                    : "Duplicate check (MICR key).");
        }

        if (!micrDup.IsSuccess)
            return Result<CheckCaptureAcceptedResponse>.Error(string.Join("; ", micrDup.Errors));

        var accountResult = await _accountResolver.ResolveAsync(
            payload.PropertyLocationId,
            payload.SiteId,
            payload.ProvidedCreditAccountNumber,
            cancellationToken);

        if (!accountResult.IsSuccess)
        {
            return accountResult.Status switch
            {
                ResultStatus.Invalid => Result<CheckCaptureAcceptedResponse>.Invalid(accountResult.ValidationErrors),
                ResultStatus.NotFound => Result<CheckCaptureAcceptedResponse>.NotFound(),
                _ => Result<CheckCaptureAcceptedResponse>.Error(string.Join("; ", accountResult.Errors))
            };
        }

        var normalized = await NormalizeImagesToWfedTiffAsync(
            payload.FrontImageTiff,
            payload.RearImageTiff,
            cancellationToken);
        if (!normalized.IsSuccess)
            return Result<CheckCaptureAcceptedResponse>.Invalid(normalized.ValidationErrors);

        var frontTiff = normalized.Value.Front;
        var rearTiff = normalized.Value.Rear;

        var fingerprint = ComputeImageFingerprint(frontTiff, rearTiff);

        var imageDup = await _submissionRepository.PrecheckActiveImageDuplicateAsync(fingerprint, cancellationToken);
        if (imageDup.Status == ResultStatus.Conflict)
        {
            return Result<CheckCaptureAcceptedResponse>.Conflict(
                imageDup.Errors.Any()
                    ? string.Join("; ", imageDup.Errors)
                    : "Duplicate check (image fingerprint).");
        }

        if (!imageDup.IsSuccess)
            return Result<CheckCaptureAcceptedResponse>.Error(string.Join("; ", imageDup.Errors));

        var submissionGuid = Guid.NewGuid();
        StoredCheckImagePaths? storedPaths = null;
        try
        {
            storedPaths = await _imageStorage.SaveAsync(
                payload.SiteId,
                payload.PropertyLocationId,
                submissionGuid,
                frontTiff,
                rearTiff,
                cancellationToken);

            var bankingDate = payload.BankingDate
                ?? _bankingDateResolver.ResolveBankingDateForCaptureUtc(DateTime.UtcNow);

            var enqueue = await _submissionRepository.TryEnqueueAsync(
                payload,
                submissionGuid,
                fingerprint,
                accountResult.Value,
                storedPaths,
                bankingDate,
                cancellationToken);

            if (!enqueue.IsSuccess)
            {
                await _imageStorage.TryDeleteAsync(storedPaths, cancellationToken);
                return enqueue.Status switch
                {
                    ResultStatus.Conflict => Result<CheckCaptureAcceptedResponse>.Conflict(
                        enqueue.Errors.Any()
                            ? string.Join("; ", enqueue.Errors)
                            : "Duplicate submission."),
                    _ => Result<CheckCaptureAcceptedResponse>.Error(string.Join("; ", enqueue.Errors))
                };
            }

            var (rdcCheckDepositId, _) = enqueue.Value;
            CheckCaptureLogging.LogQueuedForProcessing(_logger, rdcCheckDepositId, submissionGuid);

            return Result.Success(new CheckCaptureAcceptedResponse(rdcCheckDepositId, submissionGuid));
        }
        catch
        {
            if (storedPaths is not null)
                await _imageStorage.TryDeleteAsync(storedPaths, cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// Produces WFED Appendix B TIFFs for both sides. Non-TIFF uploads (e.g. PNG/JPEG) are converted first, then validated.
    /// TIFF uploads that already pass validation are left unchanged; non-compliant TIFFs are converted and re-validated (same converter as <c>POST …/convert-to-wfed-tiff</c>).
    /// </summary>
    private async Task<Result<(byte[] Front, byte[] Rear)>> NormalizeImagesToWfedTiffAsync(
        byte[] frontBytes,
        byte[] rearBytes,
        CancellationToken cancellationToken)
    {
        var front = await NormalizeOneSideAsync(
            frontBytes,
            isFront: true,
            cancellationToken);
        if (!front.IsSuccess)
            return Result<(byte[], byte[])>.Invalid(front.ValidationErrors);

        var rear = await NormalizeOneSideAsync(
            rearBytes,
            isFront: false,
            cancellationToken);
        if (!rear.IsSuccess)
            return Result<(byte[], byte[])>.Invalid(rear.ValidationErrors);

        return Result.Success((front.Value, rear.Value));
    }

    private async Task<Result<byte[]>> NormalizeOneSideAsync(
        byte[] bytes,
        bool isFront,
        CancellationToken cancellationToken)
    {
        var field = isFront ? nameof(CheckCapturePayload.FrontImageTiff) : nameof(CheckCapturePayload.RearImageTiff);

        // Rasters (PNG/JPEG, etc.): convert first, then validate — do not run TIFF/WFED checks on raw bytes.
        if (!LooksLikeTiff(bytes))
            return await ConvertToWfedTiffAndValidateAsync(bytes, isFront, field, priorValidationErrors: null, cancellationToken);

        var first = isFront
            ? await _imageValidator.ValidateFrontImageAsync(bytes, cancellationToken)
            : await _imageValidator.ValidateRearImageAsync(bytes, cancellationToken);

        if (first.IsSuccess)
            return Result.Success(bytes);

        return await ConvertToWfedTiffAndValidateAsync(
            bytes,
            isFront,
            field,
            first.ValidationErrors,
            cancellationToken);
    }

    private async Task<Result<byte[]>> ConvertToWfedTiffAndValidateAsync(
        byte[] sourceBytes,
        bool isFront,
        string field,
        IEnumerable<ValidationError>? priorValidationErrors,
        CancellationToken cancellationToken)
    {
        byte[] converted;
        try
        {
            converted = _tiffConverter.ConvertToWfedTiff(sourceBytes);
        }
        catch (Exception)
        {
            var errs = new List<ValidationError>();
            if (priorValidationErrors is not null)
                errs.AddRange(priorValidationErrors);
            errs.Add(ValidationErrors.Field(field, "Image could not be decoded or converted to WFED-compliant TIFF."));
            return Result<byte[]>.Invalid(errs);
        }

        var second = isFront
            ? await _imageValidator.ValidateFrontImageAsync(converted, cancellationToken)
            : await _imageValidator.ValidateRearImageAsync(converted, cancellationToken);

        return second.IsSuccess
            ? Result.Success(converted)
            : Result<byte[]>.Invalid(second.ValidationErrors ?? []);
    }

    private static bool LooksLikeTiff(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= 4 &&
        ((bytes[0] == 0x49 && bytes[1] == 0x49) || (bytes[0] == 0x4D && bytes[1] == 0x4D));

    private static Result ValidateBasicPayload(CheckCapturePayload payload)
    {
        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(payload.CapturedByEmployeeId))
            errors.Add(ValidationErrors.Field(nameof(payload.CapturedByEmployeeId), "Captured employee id is required."));

        if (string.IsNullOrWhiteSpace(payload.PropertyLocationId))
            errors.Add(ValidationErrors.Field(nameof(payload.PropertyLocationId), "Property location id is required."));

        if (payload.FrontImageTiff is not { Length: > 0 })
            errors.Add(ValidationErrors.Field(nameof(payload.FrontImageTiff), "Front check image is required."));

        if (payload.RearImageTiff is not { Length: > 0 })
            errors.Add(ValidationErrors.Field(nameof(payload.RearImageTiff), "Rear check image is required."));

        return errors.Count > 0 ? Result.Invalid(errors) : Result.Success();
    }

    private static string ComputeImageFingerprint(byte[] front, byte[] rear)
    {
        using var sha = SHA256.Create();
        using var stream = new MemoryStream(front.Length + rear.Length + 1);
        stream.Write(front);
        stream.WriteByte(0);
        stream.Write(rear);
        stream.Position = 0;
        var hash = sha.ComputeHash(stream);
        return Convert.ToHexString(hash);
    }
}
