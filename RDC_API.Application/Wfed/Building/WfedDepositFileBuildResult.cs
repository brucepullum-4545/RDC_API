namespace RDC_API.Application.Wfed.Building;

/// <summary>
/// Result of serializing WFED record types 01 / 10 / 20 / 61 / 25 / 50 / 52 / … / 99.
/// </summary>
public sealed record WfedDepositFileBuildResult(
    IReadOnlyList<WfedDepositFileArtifact> Files);

/// <summary>
/// One physical file on disk or stream metadata.
/// </summary>
public sealed record WfedDepositFileArtifact(
    string FileName,
    string ContentRootRelativePath,
    long ApproximateSizeBytes);
