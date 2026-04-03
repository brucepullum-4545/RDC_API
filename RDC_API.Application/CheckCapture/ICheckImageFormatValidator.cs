using Ardalis.Result;

namespace RDC_API.Application.CheckCapture;

/// <summary>
/// Validates check TIFF payloads against WFED / X9-oriented image rules (Appendix B baseline).
/// </summary>
public interface ICheckImageFormatValidator
{
    /// <summary>Validates the front image (submitted before rear in WFED ordering).</summary>
    Task<Result> ValidateFrontImageAsync(byte[] tiffBytes, CancellationToken cancellationToken);

    /// <summary>Validates the rear image.</summary>
    Task<Result> ValidateRearImageAsync(byte[] tiffBytes, CancellationToken cancellationToken);
}
