namespace RDC_API.Application.Wfed.Images;

/// <summary>
/// Decoded TIFF attributes used for Appendix B validation (independent of ImageSharp).
/// </summary>
public sealed record WfedAppendixBDecodedSide(
    bool IsFront,
    int CompressedSizeBytes,
    int BitsPerPixel,
    bool IsCcittGroup4Compression,
    int Dpi,
    int WidthPixels,
    int HeightPixels);
