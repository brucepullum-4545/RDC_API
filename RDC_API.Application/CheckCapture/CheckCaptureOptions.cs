namespace RDC_API.Application.CheckCapture;

/// <summary>
/// Tunable limits for mobile check capture validation (WFED Appendix B informs defaults).
/// Image validation slice loaded from <c>dbo.RdcApplicationSettings</c> via <see cref="RdcApplicationSettings.ToCheckCaptureOptions"/>; use <see cref="WfedDefaults"/> if the row is missing.
/// </summary>
public sealed class CheckCaptureOptions
{
    /// <summary>Minimum compressed TIFF size per side (WFED recommends ≥ 500 bytes).</summary>
    public int MinImageBytes { get; init; }

    /// <summary>Maximum compressed front image size (WFED: 130K per front segment).</summary>
    public int MaxFrontImageBytes { get; init; }

    /// <summary>Maximum compressed rear image size (WFED: 100K per rear segment).</summary>
    public int MaxRearImageBytes { get; init; }

    /// <summary>Allowed horizontal DPI values for check images.</summary>
    public int[] AllowedDpi { get; init; } = [];

    /// <summary>Minimum image width in inches (WFED Appendix B).</summary>
    public double MinWidthInches { get; init; }

    /// <summary>Maximum image width in inches.</summary>
    public double MaxWidthInches { get; init; }

    /// <summary>Minimum image height in inches.</summary>
    public double MinHeightInches { get; init; }

    /// <summary>Maximum image height in inches.</summary>
    public double MaxHeightInches { get; init; }

    /// <summary>Upper bound for item amount (WFED eligibility ceiling).</summary>
    public decimal MaxCheckAmount { get; init; }

    /// <summary>WFED-aligned defaults when no database row exists (e.g. local dev before seed).</summary>
    public static CheckCaptureOptions WfedDefaults { get; } = new()
    {
        MinImageBytes = 500,
        MaxFrontImageBytes = 130_000,
        MaxRearImageBytes = 100_000,
        AllowedDpi = [200, 240],
        MinWidthInches = 5.50,
        MaxWidthInches = 8.75,
        MinHeightInches = 2.25,
        MaxHeightInches = 4.50,
        MaxCheckAmount = 99_999_999.99m
    };
}
