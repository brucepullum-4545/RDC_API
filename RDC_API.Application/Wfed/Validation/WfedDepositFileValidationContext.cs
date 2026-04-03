using RDC_API.Application.Wfed.Building;

namespace RDC_API.Application.Wfed.Validation;

/// <summary>
/// Bundle / cash-letter / file limits and control totals (extend with balancing rules against built artifacts).
/// </summary>
public sealed record WfedDepositFileValidationContext(WfedDepositFileBuildResult BuildResult);
