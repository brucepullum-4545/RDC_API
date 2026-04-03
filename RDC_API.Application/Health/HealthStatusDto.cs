namespace RDC_API.Application.Health;

/// <summary>
/// Application health snapshot returned to API clients.
/// </summary>
public sealed record HealthStatusDto(bool IsHealthy, string ServiceName, DateTimeOffset CheckedAtUtc);
