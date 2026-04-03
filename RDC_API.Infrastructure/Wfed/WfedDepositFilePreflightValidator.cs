using Ardalis.Result;
using Microsoft.Extensions.Logging;
using RDC_API.Application.Wfed.Validation;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>
/// Reads built deposit files from disk and runs <see cref="WfedProprietaryDepositFileScanner"/> (WFED proprietary byte layout).
/// </summary>
public sealed class WfedDepositFilePreflightValidator : IWfedDepositFilePreflightValidator
{
    private readonly ILogger<WfedDepositFilePreflightValidator> _logger;

    public WfedDepositFilePreflightValidator(ILogger<WfedDepositFilePreflightValidator> logger) => _logger = logger;

    /// <inheritdoc />
    public async Task<Result> ValidateAbsolutePathsAsync(
        IReadOnlyList<string> absoluteFilePaths,
        CancellationToken cancellationToken)
    {
        if (absoluteFilePaths.Count == 0)
            return Result.Invalid(new ValidationError("Paths", "Paths", "At least one file path is required.", ValidationSeverity.Error));

        foreach (var path in absoluteFilePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(path))
                return Result.Invalid(new ValidationError("Paths", "Paths", "File path is empty.", ValidationSeverity.Error));

            if (!File.Exists(path))
                return Result.Invalid(new ValidationError("File", path, $"File not found: {path}", ValidationSeverity.Error));

            byte[] bytes;
            try
            {
                bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read deposit file for preflight");
                return Result.Invalid(new ValidationError("IO", path, "Could not read deposit file.", ValidationSeverity.Error));
            }

            var label = Path.GetFileName(path);
            var r = WfedProprietaryDepositFileScanner.Validate(bytes, label);
            if (!r.IsSuccess)
                return r;
        }

        return Result.Success();
    }
}
