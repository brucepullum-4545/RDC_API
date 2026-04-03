namespace RDC_API.Application.Wfed;

/// <summary>
/// Loads per-location WFED deposit configuration from <c>dbo.RdcPropertyDepositProfile</c> for capture validation and nightly file preparation.
/// </summary>
public interface IRdcPropertyDepositProfileRepository
{
    /// <summary>Returns the active profile for the RDC site id, or <c>null</c> if none.</summary>
    Task<RdcPropertyDepositProfile?> GetActiveBySiteIdAsync(int siteId, CancellationToken cancellationToken = default);

    /// <summary>Returns the active profile for the business property key, or <c>null</c> if none.</summary>
    Task<RdcPropertyDepositProfile?> GetActiveByPropertyLocationKeyAsync(
        string propertyLocationKey,
        CancellationToken cancellationToken = default);
}
