namespace RDC_API.Application.Wfed.Batch;

/// <summary>
/// Parameters for the daily cutoff job that builds and transmits the WFED deposit file(s).
/// </summary>
public sealed record WfedCutoffRequest(DateOnly BankingDate, bool DryRun = false);
