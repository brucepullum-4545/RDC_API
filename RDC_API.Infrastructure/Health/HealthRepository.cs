using Microsoft.Extensions.Logging;
using RDC_API.Application.Health;

namespace RDC_API.Infrastructure.Health;

/// <summary>
/// Lightweight health check; extend with database connectivity when required for production probes.
/// </summary>
public sealed class HealthRepository : IHealthRepository
{
    private readonly ILogger<HealthRepository> _logger;

    public HealthRepository(ILogger<HealthRepository> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task VerifyConnectivityAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _logger.LogDebug("Health repository connectivity check (no persistent store yet)");
        return Task.CompletedTask;
    }
}
