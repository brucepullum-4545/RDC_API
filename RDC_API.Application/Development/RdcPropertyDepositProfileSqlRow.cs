namespace RDC_API.Application.Development;

/// <summary>
/// One row shaped like <c>dbo.RdcPropertyDepositProfile</c> for LOCALTEST <c>SQLDATA/RdcPropertyDepositProfile.json</c>.
/// </summary>
public sealed class RdcPropertyDepositProfileSqlRow
{
    public long RdcPropertyDepositProfileID { get; set; }

    public DateTime RecordCreatedUtc { get; set; }

    public DateTime RecordUpdatedUtc { get; set; }

    public int SiteID { get; set; }

    public string PropertyLocationKey { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    public bool IsActive { get; set; }

    public string WellsFargoDdaAccountNumber { get; set; } = string.Empty;

    public string WellsFargoDdaRoutingNumber { get; set; } = string.Empty;

    public string? WfedVendorId { get; set; }

    public string? WfedClientEceNumber { get; set; }

    public string? CashLetterIdPattern { get; set; }

    public byte DepositBundleMethod { get; set; }

    public bool UseTestFileIndicator { get; set; }

    public string? ImmediateDestinationRoutingNumber { get; set; }

    public string? ImmediateOriginRoutingNumber { get; set; }

    public string? ImmediateOriginName { get; set; }

    public string? CompanyDiscretionaryData { get; set; }

    /// <summary>Optional base64 for <c>rowversion</c>; omitted in dev defaults.</summary>
    public string? RowVersionBase64 { get; set; }
}
