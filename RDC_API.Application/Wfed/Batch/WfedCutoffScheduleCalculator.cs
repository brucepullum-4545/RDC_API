using System.Globalization;

namespace RDC_API.Application.Wfed.Batch;

/// <inheritdoc />
public sealed class WfedCutoffScheduleCalculator : IWfedCutoffScheduleCalculator
{
    /// <inheritdoc />
    public DateTimeOffset? GetNextScheduledRunUtc(WfedScheduledCutoffOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.TimeZoneId))
            return null;

        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(options.TimeZoneId.Trim());
            var time = ParseLocalTime(options.LocalTimeOfDay);
            return ComputeNextOccurrenceUtc(time, tz);
        }
        catch (TimeZoneNotFoundException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public DateOnly GetDefaultBankingDate(string timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
            return DateOnly.FromDateTime(DateTime.UtcNow);

        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId.Trim());
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            return DateOnly.FromDateTime(localNow.Date);
        }
        catch (TimeZoneNotFoundException)
        {
            return DateOnly.FromDateTime(DateTime.UtcNow);
        }
    }

    private static TimeOnly ParseLocalTime(string? localTimeOfDay)
    {
        if (string.IsNullOrWhiteSpace(localTimeOfDay))
            return new TimeOnly(22, 0);

        return TimeOnly.Parse(localTimeOfDay.Trim(), CultureInfo.InvariantCulture);
    }

    /// <summary>Next UTC instant at which <paramref name="localTime"/> occurs on the clock in <paramref name="tz"/>.</summary>
    internal static DateTimeOffset ComputeNextOccurrenceUtc(TimeOnly localTime, TimeZoneInfo tz)
    {
        var utcNow = DateTime.UtcNow;
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, tz);
        var todayDate = localNow.Date;
        var runTodayLocal = DateTime.SpecifyKind(todayDate + localTime.ToTimeSpan(), DateTimeKind.Unspecified);
        var runTodayUtc = TimeZoneInfo.ConvertTimeToUtc(runTodayLocal, tz);

        if (utcNow < runTodayUtc)
            return new DateTimeOffset(runTodayUtc, TimeSpan.Zero);

        var tomorrowDate = todayDate.AddDays(1);
        var runTomorrowLocal = DateTime.SpecifyKind(tomorrowDate + localTime.ToTimeSpan(), DateTimeKind.Unspecified);
        var runTomorrowUtc = TimeZoneInfo.ConvertTimeToUtc(runTomorrowLocal, tz);
        return new DateTimeOffset(runTomorrowUtc, TimeSpan.Zero);
    }
}
