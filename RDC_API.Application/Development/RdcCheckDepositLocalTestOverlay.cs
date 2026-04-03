namespace RDC_API.Application.Development;

/// <summary>
/// Dev-only state not present on <c>dbo.RdcCheckDeposit</c>; kept beside SQL-shaped rows in <c>RdcCheckDeposit.json</c>.
/// Strip this object when importing JSON into SQL Server.
/// </summary>
public sealed class RdcCheckDepositLocalTestOverlay
{
    /// <summary>Maps <c>RdcCheckDepositID</c> to active WFED batch correlation while status is Processing.</summary>
    public Dictionary<long, Guid> ActiveBatchCorrelationIdByRdcCheckDepositID { get; set; } = new();
}
