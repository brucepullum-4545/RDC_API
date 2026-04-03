namespace RDC_API.Api.Models;

/// <summary>Scheduled cutoff configuration and last/next run times.</summary>
public sealed class WfedCutoffScheduleResponse
{
    public bool Enabled { get; init; }

    public string TimeZoneId { get; init; } = "";

    public string LocalTimeOfDay { get; init; } = "";

    public bool ScheduledDryRun { get; init; }

    /// <summary>Next wall-clock occurrence in UTC (based on <see cref="TimeZoneId"/> and <see cref="LocalTimeOfDay"/>). The worker only fires when <see cref="Enabled"/> is true.</summary>
    public DateTimeOffset? NextScheduledRunUtc { get; init; }

    public WfedCutoffLastRunDto? LastRun { get; init; }
}
