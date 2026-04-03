namespace RDC_API.Application.CheckCapture;

/// <summary>
/// Provides effective <see cref="CheckCaptureOptions"/> from the database (cached per scope).
/// </summary>
public interface ICheckCapturePolicy
{
    ValueTask<CheckCaptureOptions> GetAsync(CancellationToken cancellationToken = default);
}
