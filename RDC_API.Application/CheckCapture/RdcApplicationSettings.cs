namespace RDC_API.Application.CheckCapture;

/// <summary>
/// Singleton row from <c>dbo.RdcApplicationSettings</c> (id = 1). Admins change operational behavior here instead of appsettings.
/// </summary>
public sealed class RdcApplicationSettings
{
    public string FileStorageRootPath { get; init; } = string.Empty;

    public int MinImageBytes { get; init; }

    public int MaxFrontImageBytes { get; init; }

    public int MaxRearImageBytes { get; init; }

    public int[] AllowedDpi { get; init; } = [];

    public double MinWidthInches { get; init; }

    public double MaxWidthInches { get; init; }

    public double MinHeightInches { get; init; }

    public double MaxHeightInches { get; init; }

    public decimal MaxCheckAmount { get; init; }

    /// <summary>Maps image validation columns to <see cref="CheckCaptureOptions"/> for the existing validator pipeline.</summary>
    public CheckCaptureOptions ToCheckCaptureOptions() => new()
    {
        MinImageBytes = MinImageBytes,
        MaxFrontImageBytes = MaxFrontImageBytes,
        MaxRearImageBytes = MaxRearImageBytes,
        AllowedDpi = AllowedDpi,
        MinWidthInches = MinWidthInches,
        MaxWidthInches = MaxWidthInches,
        MinHeightInches = MinHeightInches,
        MaxHeightInches = MaxHeightInches,
        MaxCheckAmount = MaxCheckAmount
    };
}
