using Ardalis.Result;

namespace RDC_API.Application.CheckCapture;

/// <summary>
/// Resolves the Wells Fargo credit (DDA) account number for a property location from the central
/// <c>RdcPropertyDepositProfile</c> store (not appsettings).
/// </summary>
public interface IPropertyDepositAccountResolver
{
    /// <summary>
    /// Loads the active profile by <paramref name="siteId"/> first, then <paramref name="propertyLocationId"/>.
    /// When the client sends a credit account, it must match the registered DDA digits.
    /// </summary>
    Task<Result<string>> ResolveAsync(
        string propertyLocationId,
        int siteId,
        string? providedCreditAccountNumber,
        CancellationToken cancellationToken);
}
