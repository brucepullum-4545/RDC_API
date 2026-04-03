namespace RDC_API.Application.CheckCapture;

/// <summary>
/// MICR-derived fields captured on the iPad (before WFED type 25 normalization).
/// </summary>
public sealed class MicrCaptureData
{
    public required string RoutingNumber { get; init; }

    public required string AccountNumber { get; init; }

    public required string CheckNumber { get; init; }

    public required decimal Amount { get; init; }

    /// <summary>EPC (MICR position 44): must be space or 4 for WFED eligibility when present.</summary>
    public string? ExternalProcessingCode { get; init; }
}
