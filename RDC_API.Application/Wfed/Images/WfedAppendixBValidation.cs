using Ardalis.Result;
using RDC_API.Application.CheckCapture;

namespace RDC_API.Application.Wfed.Images;

/// <summary>
/// WFED Appendix B baseline checks shared by mobile capture and transmission-time revalidation.
/// Tunable limits come from <see cref="CheckCaptureOptions"/> (database or <see cref="CheckCaptureOptions.WfedDefaults"/>).
/// </summary>
public static class WfedAppendixBValidation
{
    /// <summary>Validates one side after the TIFF has been decoded to metadata.</summary>
    public static Result ValidateDecodedSide(WfedAppendixBDecodedSide side, CheckCaptureOptions options)
    {
        var errs = new List<ValidationError>();
        var label = side.IsFront ? "front" : "rear";
        var maxBytes = side.IsFront ? options.MaxFrontImageBytes : options.MaxRearImageBytes;

        if (side.CompressedSizeBytes < options.MinImageBytes)
        {
            errs.Add(Ve(
                "Image",
                $"{label} image is smaller than the minimum allowed ({options.MinImageBytes} bytes)."));
        }

        if (side.CompressedSizeBytes > maxBytes)
        {
            errs.Add(Ve(
                "Image",
                $"{label} image exceeds maximum compressed size ({maxBytes} bytes) per WFED Appendix B."));
        }

        if (!options.AllowedDpi.Contains(side.Dpi))
        {
            var allowed = string.Join(" or ", options.AllowedDpi);
            errs.Add(Ve(
                "Image",
                $"{label} image resolution must be {allowed} DPI per WFED Appendix B."));
        }

        var widthInches = side.WidthPixels / (double)side.Dpi;
        var heightInches = side.HeightPixels / (double)side.Dpi;

        if (widthInches < options.MinWidthInches || widthInches > options.MaxWidthInches
            || heightInches < options.MinHeightInches || heightInches > options.MaxHeightInches)
        {
            errs.Add(Ve(
                "Image",
                $"{label} image physical dimensions are outside WFED Appendix B ranges at {side.Dpi} DPI."));
        }

        if (!side.IsCcittGroup4Compression)
        {
            errs.Add(Ve(
                "Image",
                $"{label} image must use CCITT Group 4 compression per WFED Appendix B."));
        }

        if (side.BitsPerPixel != 1 && side.BitsPerPixel != 8)
        {
            errs.Add(Ve(
                "Image",
                $"{label} image must be bi-tonal (1 or 8 bits per pixel) for capture; prefer 1 bpp for WFED."));
        }

        return errs.Count > 0 ? Result.Invalid(errs) : Result.Success();
    }

    private static ValidationError Ve(string identifier, string message) =>
        new(identifier, identifier, message, ValidationSeverity.Error);
}
