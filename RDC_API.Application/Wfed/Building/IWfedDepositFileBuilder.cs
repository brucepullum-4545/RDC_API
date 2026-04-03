using Ardalis.Result;

namespace RDC_API.Application.Wfed.Building;

/// <summary>
/// Produces WFED proprietary X9.37-style deposit file bytes (80-byte fixed records; type 52 per Appendix B).
/// </summary>
public interface IWfedDepositFileBuilder
{
    Task<Result<WfedDepositFileBuildResult>> BuildAsync(
        WfedDepositFileBuildRequest request,
        CancellationToken cancellationToken);
}
