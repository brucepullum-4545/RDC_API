namespace RDC_API.Application.DepositProviders;

/// <summary>Wells Fargo Electronic Deposit (WFED) — sole supported integration for this release.</summary>
public sealed class WellsFargoWfedDepositBankProvider : IRdcDepositBankProvider
{
    /// <inheritdoc />
    public string ProviderKey => DepositBankProviderKeys.WellsFargoWfed;

    /// <inheritdoc />
    public string DisplayName => "Wells Fargo (WFED)";

    /// <inheritdoc />
    public string DepositFileFormatDescription =>
        "Wells Fargo Electronic Deposit proprietary X9.37-style file (80-byte records; type 52 image per WFED Reference Guide)";
}
