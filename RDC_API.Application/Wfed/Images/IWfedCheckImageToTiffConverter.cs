using RDC_API.Application.CheckCapture;

namespace RDC_API.Application.Wfed.Images;

/// <summary>
/// Converts client-captured rasters (PNG, JPEG, etc.) to WFED Appendix B TIFF: bi-level, CCITT Group 4, 200 DPI,
/// scaled to physical limits. Validate returned bytes with <see cref="ICheckImageFormatValidator"/> (same rules as direct TIFF capture).
/// </summary>
public interface IWfedCheckImageToTiffConverter
{
    /// <summary>Encode the source bytes as a TIFF. Throws if the input is not a decodable image.</summary>
    byte[] ConvertToWfedTiff(ReadOnlySpan<byte> sourceImageBytes);
}
