using Ardalis.Result;
using RDC_API.Application.Wfed.Building;
using RDC_API.Application.Wfed.Validation;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>
/// Final WFED check before transmit: resolves absolute paths from the build result and runs
/// <see cref="IWfedDepositFilePreflightValidator"/> (binary scan + per-record PDF rules).
/// </summary>
public sealed class WfedDepositFileAggregateValidator : IWfedDepositFileValidator
{
    private readonly IWfedDepositArtifactPathResolver _pathResolver;
    private readonly IWfedDepositFilePreflightValidator _preflight;

    public WfedDepositFileAggregateValidator(
        IWfedDepositArtifactPathResolver pathResolver,
        IWfedDepositFilePreflightValidator preflight)
    {
        _pathResolver = pathResolver;
        _preflight = preflight;
    }

    /// <inheritdoc />
    public async Task<Result> ValidateAsync(WfedDepositFileValidationContext context, CancellationToken cancellationToken)
    {
        if (context.BuildResult.Files.Count == 0)
            return Result.Success();

        var paths = _pathResolver.ToAbsolutePaths(context.BuildResult);
        return await _preflight.ValidateAbsolutePathsAsync(paths, cancellationToken).ConfigureAwait(false);
    }
}
