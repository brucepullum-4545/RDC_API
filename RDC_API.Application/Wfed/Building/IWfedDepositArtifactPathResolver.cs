namespace RDC_API.Application.Wfed.Building;

/// <summary>
/// Maps build artifacts to absolute paths for transmission clients.
/// </summary>
public interface IWfedDepositArtifactPathResolver
{
    IReadOnlyList<string> ToAbsolutePaths(WfedDepositFileBuildResult buildResult);
}
