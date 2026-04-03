namespace RDC_API.Application.Wfed.Batch;

/// <summary>
/// One queued row plus fields needed to build WFED records and load images (aligns with <c>dbo.RdcCheckDeposit</c>).
/// </summary>
public sealed record WfedQueuedDepositDetail(
    long RdcCheckDepositId,
    int SiteId,
    DateOnly BankingDate,
    string RoutingNumber,
    string AccountNumber,
    string CheckNumber,
    decimal Amount,
    string? DepositAccountNumber,
    string FrontImageStoredPath,
    string RearImageStoredPath,
    string ImageFingerprintSha256Hex,
    int EmployeeId,
    Guid? SubmissionGuid);
