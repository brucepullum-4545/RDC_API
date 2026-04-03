namespace RDC_API.Api.Models;

/// <summary>
/// Inbound Wells Fargo confirmation file (Appendix C — not the same layout as outbound deposit records).
/// </summary>
public sealed class WfedConfirmationIngestFormModel
{
    public IFormFile? File { get; set; }

    /// <summary>True when the file came from the production confirmation feed.</summary>
    public bool FromProductionFeed { get; set; }
}
