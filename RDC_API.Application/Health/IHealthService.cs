namespace RDC_API.Application.Health;

/// <summary>
/// Orchestrates health status for the API.
/// </summary>
public interface IHealthService
{
    /// <summary>
    /// Returns current health status after verifying dependencies via the repository layer.
    /// </summary>
    Task<HealthStatusDto> GetStatusAsync(CancellationToken cancellationToken);
}
