namespace RDC_API.Api.Models;

/// <summary>
/// Multipart form binding for iPad check capture uploads.
/// </summary>
public sealed class CheckCaptureFormModel
{
    public string CapturedByEmployeeId { get; set; } = string.Empty;

    public string PropertyLocationId { get; set; } = string.Empty;

    /// <summary>Optional when the property’s DDA is configured server-side.</summary>
    public string? WellsFargoCreditAccountNumber { get; set; }

    public string MicrRoutingNumber { get; set; } = string.Empty;

    public string MicrAccountNumber { get; set; } = string.Empty;

    public string MicrCheckNumber { get; set; } = string.Empty;

    /// <summary>Maps to RDC <c>SiteID</c>; must be an integer string.</summary>
    public string SiteId { get; set; } = string.Empty;

    /// <summary>Maps to RDC <c>EmployeeID</c>; must be an integer string.</summary>
    public string EmployeeId { get; set; } = string.Empty;

    /// <summary>Optional; when set, persisted as <c>BankingDate</c> instead of server-resolved date.</summary>
    public string? BankingDate { get; set; }

    /// <summary>Maps to <c>AccountOrderItemID</c> (order integration); default 0.</summary>
    public string AccountOrderItemId { get; set; } = "0";

    public string DeviceId { get; set; } = string.Empty;

    public string AppVersion { get; set; } = string.Empty;

    /// <summary>Decimal amount as a string (e.g. 123.45).</summary>
    public string MicrAmount { get; set; } = string.Empty;

    public string? MicrExternalProcessingCode { get; set; }

    public IFormFile? FrontImage { get; set; }

    public IFormFile? RearImage { get; set; }
}
