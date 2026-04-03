namespace RDC_API.Application.Wfed.Validation;

/// <summary>
/// Structural caps for packing (WFED Reference Guide — confirm with PDF; transmission path may vary).
/// </summary>
public static class WfedTransmissionLimits
{
    /// <summary>Maximum combined type 61 + type 25 records per bundle.</summary>
    public const int MaxType61Plus25PerBundle = 300;

    /// <summary>Maximum items per cash letter (type 61 + 25 + returns, per project guidelines).</summary>
    public const int MaxItemsPerCashLetter = 9_750;

    /// <summary>Maximum bundles per cash letter.</summary>
    public const int MaxBundlesPerCashLetter = 299;

    /// <summary>Practical SAFE-oriented file size ceiling (bytes) — split files if larger.</summary>
    public const long PracticalMaxFileSizeBytes = 1_000_000_000;
}
