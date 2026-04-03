namespace RDC_API.Application.DepositProviders;

/// <summary>
/// Identifies the active bank integration for remote deposit capture. All work in this phase targets Wells Fargo WFED;
/// additional banks can be added later as new implementations while sharing capture, queue, and persistence logic.
/// </summary>
public interface IRdcDepositBankProvider
{
    /// <summary>Stable key for config, routing, and logs (e.g. <see cref="DepositBankProviderKeys.WellsFargoWfed"/>).</summary>
    string ProviderKey { get; }

    /// <summary>Human-readable label for operations and telemetry.</summary>
    string DisplayName { get; }

    /// <summary>Short description of the outbound deposit file format this integration produces.</summary>
    string DepositFileFormatDescription { get; }
}
