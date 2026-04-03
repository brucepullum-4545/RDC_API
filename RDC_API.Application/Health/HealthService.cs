using Microsoft.Extensions.Logging;

namespace RDC_API.Application.Health;

public sealed class HealthService : IHealthService
{
    private const string ServiceName = "RDC_API";

    private readonly IHealthRepository _healthRepository;
    private readonly ILogger<HealthService> _logger;

    public HealthService(IHealthRepository healthRepository, ILogger<HealthService> logger)
    {
        _healthRepository = healthRepository;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<HealthStatusDto> GetStatusAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("Evaluating application health");

        await _healthRepository.VerifyConnectivityAsync(cancellationToken);

        return new HealthStatusDto(true, ServiceName, DateTimeOffset.UtcNow);
    }
}
