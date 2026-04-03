using Ardalis.Result;
using RDC_API.Application.CheckCapture;
using RDC_API.Application.Wfed;

namespace RDC_API.Infrastructure.CheckCapture;

/// <summary>
/// Resolves Wells Fargo DDA from <see cref="RdcPropertyDepositProfile"/> (central database), not configuration files.
/// Requires an active profile per property; optional request-supplied account must match the registered DDA.
/// </summary>
public sealed class DatabasePropertyDepositAccountResolver : IPropertyDepositAccountResolver
{
    private readonly IRdcPropertyDepositProfileRepository _profiles;

    public DatabasePropertyDepositAccountResolver(IRdcPropertyDepositProfileRepository profiles)
    {
        _profiles = profiles;
    }

    /// <inheritdoc />
    public async Task<Result<string>> ResolveAsync(
        string propertyLocationId,
        int siteId,
        string? providedCreditAccountNumber,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var profile =
            await _profiles.GetActiveBySiteIdAsync(siteId, cancellationToken).ConfigureAwait(false)
            ?? await _profiles.GetActiveByPropertyLocationKeyAsync(propertyLocationId, cancellationToken)
                .ConfigureAwait(false);

        if (profile is null)
        {
            return Result<string>.Invalid(
                Field(
                    nameof(propertyLocationId),
                    "This property is not registered for deposit processing. Add an active row to RdcPropertyDepositProfile (SiteID and PropertyLocationKey) with Wells Fargo DDA and routing."));
        }

        var registeredDda = DigitsOnly(profile.WellsFargoDdaAccountNumber);
        if (registeredDda.Length is 0 or > 17)
        {
            return Result<string>.Error(
                "Deposit profile for this site has an invalid WellsFargoDdaAccountNumber; fix data in RdcPropertyDepositProfile.");
        }

        if (!string.IsNullOrWhiteSpace(providedCreditAccountNumber))
        {
            var provided = DigitsOnly(providedCreditAccountNumber);
            if (provided.Length is 0 or > 17)
            {
                return Result<string>.Invalid(
                    Field(
                        nameof(providedCreditAccountNumber),
                        "Credit account number must be 1–17 digits."));
            }

            if (!string.Equals(provided, registeredDda, StringComparison.Ordinal))
            {
                return Result<string>.Invalid(
                    Field(
                        nameof(providedCreditAccountNumber),
                        "Provided credit account does not match the Wells Fargo DDA registered for this property."));
            }
        }

        return Result.Success(registeredDda);
    }

    private static string DigitsOnly(string value) =>
        string.Concat(value.Where(char.IsAsciiDigit));

    private static ValidationError Field(string identifier, string message) =>
        new(identifier, identifier, message, ValidationSeverity.Error);
}
