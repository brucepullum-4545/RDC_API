namespace RDC_API.Application.Development;

/// <summary>Root JSON document for <c>SQLDATA/RdcCheckDeposit.json</c>.</summary>
public sealed class RdcCheckDepositJsonFile
{
    /// <summary>Rows matching <c>dbo.RdcCheckDeposit</c> columns.</summary>
    public List<RdcCheckDepositSqlRow> RdcCheckDeposit { get; set; } = new();

    /// <summary>Optional; omit or null when exporting for SQL.</summary>
    public RdcCheckDepositLocalTestOverlay? LocalTest { get; set; }
}
