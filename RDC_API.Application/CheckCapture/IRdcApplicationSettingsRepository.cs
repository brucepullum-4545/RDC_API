namespace RDC_API.Application.CheckCapture;

/// <summary>
/// Reads the singleton <c>dbo.RdcApplicationSettings</c> row (global file storage root, WFED capture limits, etc.).
/// </summary>
public interface IRdcApplicationSettingsRepository
{
    /// <summary>Returns <c>null</c> if the row is missing (caller should fall back to <see cref="CheckCaptureOptions.WfedDefaults"/> and log).</summary>
    Task<RdcApplicationSettings?> GetAsync(CancellationToken cancellationToken = default);
}
