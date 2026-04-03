namespace RDC_API.Application.Wfed.Banking;

/// <summary>
/// Resolves the Wells Fargo <em>banking date</em> for a capture or batch (property timezone and cutoff rules belong here when implemented).
/// </summary>
public interface IWfedBankingDateResolver
{
    /// <summary>Banking calendar date for an inbound capture (UTC clock input).</summary>
    DateOnly ResolveBankingDateForCaptureUtc(DateTime utcTimestamp);
}
