using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Tiff;
using SixLabors.ImageSharp.Formats.Tiff.Constants;
using SixLabors.ImageSharp.Metadata;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace RDC_API.Infrastructure.Wfed.TestTransmission;

/// <summary>
/// Converts arbitrary raster captures (PNG/JPEG) to WFED-oriented TIFF: bi-level, CCITT Group 4, 200 DPI.
/// </summary>
public static class WfedSampleImageConverter
{
    /// <summary>Default DPI per WFED Appendix B (also allow 240).</summary>
    public const int DefaultDpi = 200;

    /// <summary>
    /// Loads an image, scales to fit Appendix B physical maximums at <see cref="DefaultDpi"/>, binarizes, and encodes TIFF CCITT G4.
    /// </summary>
    public static byte[] ConvertToWfedTiff(ReadOnlySpan<byte> sourceImageBytes)
    {
        using var image = Image.Load<Rgba32>(sourceImageBytes);

        var maxW = (int)(8.75 * DefaultDpi);
        var maxH = (int)(4.5 * DefaultDpi);
        image.Mutate(x =>
        {
            x.Resize(new ResizeOptions
            {
                Mode = ResizeMode.Max,
                Size = new Size(maxW, maxH),
            });
            x.Grayscale();
        });

        using var gray = image.CloneAs<L8>();
        Binarize(gray, whiteThreshold: 200);

        gray.Metadata.HorizontalResolution = DefaultDpi;
        gray.Metadata.VerticalResolution = DefaultDpi;
        gray.Metadata.ResolutionUnits = PixelResolutionUnit.PixelsPerInch;

        using var ms = new MemoryStream();
        var encoder = new TiffEncoder
        {
            Compression = TiffCompression.CcittGroup4Fax,
        };
        gray.SaveAsTiff(ms, encoder);
        return ms.ToArray();
    }

    private static void Binarize(Image<L8> image, byte whiteThreshold)
    {
        image.ProcessPixelRows(accessor =>
        {
            for (var y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (var x = 0; x < row.Length; x++)
                {
                    var v = row[x].PackedValue;
                    row[x] = v >= whiteThreshold ? new L8(255) : new L8(0);
                }
            }
        });
    }
}
