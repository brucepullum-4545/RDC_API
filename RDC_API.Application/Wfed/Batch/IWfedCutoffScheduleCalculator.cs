namespace RDC_API.Application.Wfed.Batch;

/// <summary>Computes next scheduled run (UTC) and default banking date from <see cref="WfedScheduledCutoffOptions"/>.</summary>
public interface IWfedCutoffScheduleCalculator
{
    /// <summary>Next wall-clock occurrence of <see cref="WfedScheduledCutoffOptions.LocalTimeOfDay"/> in <see cref="WfedScheduledCutoffOptions.TimeZoneId"/>, in UTC.</summary>
    DateTimeOffset? GetNextScheduledRunUtc(WfedScheduledCutoffOptions options);

    /// <summary>Current calendar date in the configured cutoff time zone (for default banking date on manual/scheduled run).</summary>
    DateOnly GetDefaultBankingDate(string timeZoneId);
}
