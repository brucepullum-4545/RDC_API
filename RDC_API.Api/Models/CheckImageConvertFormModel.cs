namespace RDC_API.Api.Models;

/// <summary>Raster upload (PNG, JPEG, etc.) to convert to WFED TIFF.</summary>
public sealed class CheckImageConvertFormModel
{
    /// <summary>Check front or back photo.</summary>
    public IFormFile? Image { get; set; }

    /// <summary>Use <c>rear</c> for rear-side compressed size limits (100K); otherwise front (130K).</summary>
    public string Side { get; set; } = "front";
}
