namespace RDC_API.Api.Models;

/// <summary>
/// Triggers the cutoff batch (ops or scheduler) — banking date must align with Wells Fargo ledger rules.
/// </summary>
public sealed class WfedCutoffRunRequest
{
    /// <summary>Business date for the deposit file. When omitted, uses the current date in the configured cutoff time zone (<c>Wfed:ScheduledCutoff:TimeZoneId</c>).</summary>
    public DateOnly? BankingDate { get; set; }

    /// <summary>
    /// If true, returns how many items are queued for the banking date only — no build, preflight validation, transmit, or status changes.
    /// </summary>
    public bool DryRun { get; set; }
}
