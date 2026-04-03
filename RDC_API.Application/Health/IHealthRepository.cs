namespace RDC_API.Application.Health;

/// <summary>
/// Data-access abstraction for health checks (e.g. database connectivity).
/// </summary>
public interface IHealthRepository
{
    /// <summary>
    /// Verifies that backing stores required for a healthy API are reachable.
    /// </summary>
    Task VerifyConnectivityAsync(CancellationToken cancellationToken);
}
