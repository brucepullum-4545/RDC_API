namespace RDC_API.Application.CheckCapture;

/// <summary>
/// Normalized input for validation after the API reads multipart or other transport.
/// </summary>
public sealed class CheckCapturePayload
{
    public required string CapturedByEmployeeId { get; init; }

    public required string PropertyLocationId { get; init; }

    /// <summary>Maps to <c>dbo.RdcCheckDeposit.SiteID</c>.</summary>
    public required int SiteId { get; init; }

    /// <summary>Maps to <c>dbo.RdcCheckDeposit.EmployeeID</c>.</summary>
    public required int EmployeeId { get; init; }

    /// <summary>Maps to <c>dbo.RdcCheckDeposit.AccountOrderItemID</c> until order integration exists.</summary>
    public int AccountOrderItemId { get; init; }

    /// <summary>When set, persisted to <c>dbo.RdcCheckDeposit.BankingDate</c>; otherwise resolved at enqueue time from UTC.</summary>
    public DateOnly? BankingDate { get; init; }

    public required string DeviceId { get; init; }

    public required string AppVersion { get; init; }

    public required string IpAddress { get; init; }

    /// <summary>When set, digits must match the DDA in <c>RdcPropertyDepositProfile</c> for this site.</summary>
    public string? ProvidedCreditAccountNumber { get; init; }

    public required MicrCaptureData Micr { get; init; }

    /// <summary>Front image bytes (prefer client-produced WFED TIFF; server may convert raster to TIFF if validation fails).</summary>
    public required byte[] FrontImageTiff { get; init; }

    /// <summary>Rear image bytes (prefer client-produced WFED TIFF; server may convert raster to TIFF if validation fails).</summary>
    public required byte[] RearImageTiff { get; init; }
}
