namespace RDC_API.Application.Wfed.Building;

/// <summary>
/// Input to build one logical WFED deposit file (may split into multiple physical files when limits require).
/// </summary>
public sealed record WfedDepositFileBuildRequest(
    DateOnly BankingDate,
    Guid BatchCorrelationId,
    IReadOnlyList<long> RdcCheckDepositIds);
