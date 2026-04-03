using Ardalis.Result;

namespace RDC_API.Application.Wfed.Validation;

/// <summary>
/// Final gate on built deposit file <em>bytes</em> before SAFE/transmission: walks the WFED proprietary layout
/// (80-byte fixed records plus variable type 52) and applies PDF-aligned checks via <see cref="WfedX937FixedRecordValidator"/>.
/// </summary>
public interface IWfedDepositFilePreflightValidator
{
    /// <summary>
    /// Validates one or more on-disk files (absolute paths). Does not transmit or mutate files.
    /// </summary>
    Task<Result> ValidateAbsolutePathsAsync(
        IReadOnlyList<string> absoluteFilePaths,
        CancellationToken cancellationToken);
}
