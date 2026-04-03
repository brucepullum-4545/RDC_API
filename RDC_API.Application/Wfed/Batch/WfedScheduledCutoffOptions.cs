namespace RDC_API.Application.Wfed.Batch;

/// <summary>Nightly cutoff schedule (in-process <see cref="Microsoft.Extensions.Hosting.IHostedService"/>).</summary>
public sealed class WfedScheduledCutoffOptions
{
    public const string SectionName = "Wfed:ScheduledCutoff";

    /// <summary>When true, the host runs <see cref="IWfedCutoffBatchOrchestrator"/> at <see cref="LocalTimeOfDay"/> in <see cref="TimeZoneId"/>.</summary>
    public bool Enabled { get; set; }

    /// <summary>IANA or Windows time zone id (e.g. <c>America/New_York</c>). Used for banking date and schedule.</summary>
    public string TimeZoneId { get; set; } = "America/New_York";

    /// <summary>Local time of day for the run (e.g. <c>22:00</c> or <c>22:00:00</c>).</summary>
    public string LocalTimeOfDay { get; set; } = "22:00";

    /// <summary>When true, scheduled invocations use <see cref="WfedCutoffRequest.DryRun"/> (preview only). Manual POST can override.</summary>
    public bool ScheduledDryRun { get; set; }
}
