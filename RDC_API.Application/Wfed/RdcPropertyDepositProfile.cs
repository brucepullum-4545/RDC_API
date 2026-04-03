namespace RDC_API.Application.Wfed;

/// <summary>
/// Stored configuration for a Public Storage property/location used to build WFED deposit files
/// (credit/type 61 context, routing, ISN vendor scope, bundle method, test vs production).
/// </summary>
public sealed class RdcPropertyDepositProfile
{
    public long RdcPropertyDepositProfileId { get; init; }

    public DateTimeOffset RecordCreatedUtc { get; init; }

    public DateTimeOffset RecordUpdatedUtc { get; init; }

    public int SiteId { get; init; }

    /// <summary>Business key (e.g. Public Storage property id string) matching mobile/API correlation.</summary>
    public string PropertyLocationKey { get; init; } = string.Empty;

    public string? DisplayName { get; init; }

    public bool IsActive { get; init; }

    /// <summary>Wells Fargo DDA (credit account) digits for type 61 / deposit credit — up to 17 digits.</summary>
    public string WellsFargoDdaAccountNumber { get; init; } = string.Empty;

    /// <summary>ABA routing number associated with the DDA (immediate destination context for the credit).</summary>
    public string WellsFargoDdaRoutingNumber { get; init; } = string.Empty;

    /// <summary>Vendor identifier length rules per WFED for ISN assignment on type 61 / 25.</summary>
    public string? WfedVendorId { get; init; }

    /// <summary>Customer ECE / implementation-specific endpoint identifier from Wells Fargo setup.</summary>
    public string? WfedClientEceNumber { get; init; }

    /// <summary>Optional pattern or prefix for cash letter identifiers when generating nightly files.</summary>
    public string? CashLetterIdPattern { get; init; }

    public WfedDepositBundleMethod DepositBundleMethod { get; init; }

    /// <summary>When true, file headers and discretionary data follow test/sandbox conventions agreed with the bank.</summary>
    public bool UseTestFileIndicator { get; init; }

    /// <summary>Optional immediate destination RT (e.g. Wells Fargo processing) for X9/WFED file header.</summary>
    public string? ImmediateDestinationRoutingNumber { get; init; }

    /// <summary>Optional origin RT for file header (company / collecting bank context).</summary>
    public string? ImmediateOriginRoutingNumber { get; init; }

    /// <summary>Optional immediate origin name (X9-style 23-char field) for file/bundle headers.</summary>
    public string? ImmediateOriginName { get; init; }

    /// <summary>Optional discretionary company data for records that accept it (e.g. type 61 / implementation-specific).</summary>
    public string? CompanyDiscretionaryData { get; init; }

    /// <summary>SQL Server rowversion for optimistic concurrency on future updates.</summary>
    public byte[] RowVersion { get; init; } = Array.Empty<byte>();
}
