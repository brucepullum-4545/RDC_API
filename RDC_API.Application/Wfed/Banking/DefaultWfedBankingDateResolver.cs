namespace RDC_API.Application.Wfed.Banking;

/// <summary>
/// Default production resolver: banking date from UTC. Register a different <see cref="IWfedBankingDateResolver"/>
/// when property time zone and bank ledger cutoff are required.
/// </summary>
public sealed class DefaultWfedBankingDateResolver : IWfedBankingDateResolver
{
    /// <inheritdoc />
    public DateOnly ResolveBankingDateForCaptureUtc(DateTime utcTimestamp) =>
        DateOnly.FromDateTime(DateTime.SpecifyKind(utcTimestamp, DateTimeKind.Utc));
}
