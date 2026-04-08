using Ardalis.Result;
using Microsoft.Extensions.Logging;
using RDC_API.Application.CheckCapture;
using RDC_API.Application.Wfed.Images;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Tiff;
using SixLabors.ImageSharp.Formats.Tiff.Constants;
using SixLabors.ImageSharp.Metadata;

namespace RDC_API.Infrastructure.CheckCapture;

/// <summary>
/// Validates TIFF check images using WFED Appendix B baseline rules (bi-tonal, CCITT G4, DPI, physical size, byte limits).
/// </summary>
public sealed class TiffCheckImageFormatValidator : ICheckImageFormatValidator
{
    private readonly ICheckCapturePolicy _policy;
    private readonly ILogger<TiffCheckImageFormatValidator> _logger;

    public TiffCheckImageFormatValidator(
        ICheckCapturePolicy policy,
        ILogger<TiffCheckImageFormatValidator> logger)
    {
        _policy = policy;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result> ValidateFrontImageAsync(byte[] tiffBytes, CancellationToken cancellationToken) =>
        await ValidateAsync(tiffBytes, isFront: true, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<Result> ValidateRearImageAsync(byte[] tiffBytes, CancellationToken cancellationToken) =>
        await ValidateAsync(tiffBytes, isFront: false, cancellationToken).ConfigureAwait(false);

    private async Task<Result> ValidateAsync(byte[] tiffBytes, bool isFront, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var options = await _policy.GetAsync(cancellationToken).ConfigureAwait(false);
        var maxBytes = isFront ? options.MaxFrontImageBytes : options.MaxRearImageBytes;
        var side = isFront ? "front" : "rear";

        if (tiffBytes.Length < options.MinImageBytes)
        {
            return Result.Invalid(ValidationError(
                "Image",
                $"{side} image is smaller than the minimum allowed ({options.MinImageBytes} bytes)."));
        }

        if (tiffBytes.Length > maxBytes)
        {
            return Result.Invalid(ValidationError(
                "Image",
                $"{side} image exceeds maximum compressed size ({maxBytes} bytes) per WFED Appendix B."));
        }

        if (tiffBytes.Length < 4 || (tiffBytes[0] != 0x49 || tiffBytes[1] != 0x49) && (tiffBytes[0] != 0x4D || tiffBytes[1] != 0x4D))
        {
            return Result.Invalid(ValidationError(
                "Image",
                $"{side} image must be a TIFF (little-endian II or big-endian MM header)."));
        }

        try
        {
            using var image = Image.Load(tiffBytes);
            var frame = image.Frames.RootFrame;
            var tiffMeta = frame.Metadata.GetTiffMetadata();

            if (tiffMeta is null)
            {
                return Result.Invalid(ValidationError(
                    "Image",
                    $"{side} image is not a valid TIFF frame for check exchange."));
            }

            if (tiffMeta.Compression != TiffCompression.CcittGroup4Fax)
            {
                return Result.Invalid(ValidationError(
                    "Image",
                    $"{side} image must use CCITT Group 4 (Tiff compression 4) per WFED Appendix B."));
            }

            var photo = tiffMeta.PhotometricInterpretation;
            if (photo is not TiffPhotometricInterpretation.WhiteIsZero
                and not TiffPhotometricInterpretation.BlackIsZero)
            {
                return Result.Invalid(ValidationError(
                    "Image",
                    $"{side} image must be bi-tonal (photometric white/black is zero)."));
            }

            var bits = image.PixelType.BitsPerPixel;
            if (bits == 8)
                _logger.LogWarning("{Side} image is 8 bpp; WFED expects bi-tonal 1 bpp — verify with bank testing", side);

            // G4 + bilevel photometric implies bi-tonal on the wire; decoders may surface RGB/RGBA pixel buffers with bpp 24/32.
            var bitsForAppendixB = BitsPerPixelForAppendixB(bits, tiffMeta.Compression, tiffMeta.PhotometricInterpretation);

            var dpi = ResolveDpi(image.Metadata);
            if (dpi is null || !options.AllowedDpi.Contains(dpi.Value))
            {
                var allowed = string.Join(" or ", options.AllowedDpi);
                return Result.Invalid(ValidationError(
                    "Image",
                    $"{side} image resolution must be {allowed} DPI per WFED Appendix B."));
            }

            var decoded = new WfedAppendixBDecodedSide(
                isFront,
                tiffBytes.Length,
                bitsForAppendixB,
                tiffMeta.Compression == TiffCompression.CcittGroup4Fax,
                dpi.Value,
                image.Width,
                image.Height);

            var appendix = WfedAppendixBValidation.ValidateDecodedSide(decoded, options);
            if (!appendix.IsSuccess)
                return appendix;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                "Failed to parse {Side} check image (TIFF decode or validation error)",
                side);
            _logger.LogDebug(ex, "TIFF decode failure detail for {Side}", side);
            return Result.Invalid(ValidationError(
                "Image",
                $"{side} image could not be decoded as a valid TIFF."));
        }

        return Result.Success();
    }

    /// <summary>
    /// Maps decoded pixel buffer bpp to values suitable for <see cref="WfedAppendixBValidation"/> when TIFF tags describe CCITT G4 bilevel data.
    /// </summary>
    private static int BitsPerPixelForAppendixB(
        int decodedBitsPerPixel,
        TiffCompression? compression,
        TiffPhotometricInterpretation? photometric)
    {
        if (compression != TiffCompression.CcittGroup4Fax)
            return decodedBitsPerPixel;

        if (photometric is not TiffPhotometricInterpretation.WhiteIsZero
            and not TiffPhotometricInterpretation.BlackIsZero)
            return decodedBitsPerPixel;

        if (decodedBitsPerPixel is 1 or 8)
            return decodedBitsPerPixel;

        return 1;
    }

    private static int? ResolveDpi(ImageMetadata metadata)
    {
        if (metadata.ResolutionUnits == PixelResolutionUnit.AspectRatio)
            return null;

        var horizontal = metadata.HorizontalResolution;
        var vertical = metadata.VerticalResolution;
        if (horizontal <= 0 || vertical <= 0)
            return null;

        var h = ToPixelsPerInch(metadata.ResolutionUnits, horizontal);
        var v = ToPixelsPerInch(metadata.ResolutionUnits, vertical);
        if (h is null || v is null)
            return null;

        if (Math.Abs(h.Value - v.Value) > 1)
            return null;

        return (int)Math.Round(h.Value);
    }

    private static double? ToPixelsPerInch(PixelResolutionUnit unit, double value) =>
        unit switch
        {
            PixelResolutionUnit.PixelsPerInch => value,
            PixelResolutionUnit.PixelsPerMeter => value * 0.0254,
            _ => null
        };

    private static ValidationError ValidationError(string identifier, string message) =>
        new(identifier, identifier, message, ValidationSeverity.Error);
}
