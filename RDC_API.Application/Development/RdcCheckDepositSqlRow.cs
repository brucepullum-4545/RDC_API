namespace RDC_API.Application.Development;

/// <summary>
/// One row shaped like <c>dbo.RdcCheckDeposit</c> for LOCALTEST <c>SQLDATA/RdcCheckDeposit.json</c>.
/// Property names match SQL column identifiers so exports align with bulk insert / SSMS JSON.
/// </summary>
public sealed class RdcCheckDepositSqlRow
{
    public long RdcCheckDepositID { get; set; }

    public DateTime RecordDateTime { get; set; }

    public DateTime LastUpdate { get; set; }

    public DateOnly BankingDate { get; set; }

    public int SiteID { get; set; }

    public int AccountOrderItemID { get; set; }

    public string AccountNumber { get; set; } = string.Empty;

    public string RoutingNumber { get; set; } = string.Empty;

    public string CheckNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public int EmployeeID { get; set; }

    public int StatusTypeID { get; set; }

    public string DeviceID { get; set; } = string.Empty;

    public string AppVersion { get; set; } = string.Empty;

    public string IPAddress { get; set; } = string.Empty;

    public string ImageFingerprintSha256 { get; set; } = string.Empty;

    public string FrontImageStoredPath { get; set; } = string.Empty;

    public string RearImageStoredPath { get; set; } = string.Empty;

    public Guid? SubmissionGuid { get; set; }

    public string? DepositAccountNumber { get; set; }
}
