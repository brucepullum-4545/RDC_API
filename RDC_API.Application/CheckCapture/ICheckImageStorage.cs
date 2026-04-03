namespace RDC_API.Application.CheckCapture;

/// <summary>
/// Persists validated check TIFF bytes to the file server under a per-property folder tree.
/// Images must already satisfy server-side WFED Appendix B validation before calling <see cref="SaveAsync"/>.
/// </summary>
public interface ICheckImageStorage
{
    /// <summary>
    /// Writes front/rear TIFF files under <c>properties/{siteId}/{propertyKey}/{submissionGuid}/</c> (folder created if missing).
    /// Returns paths relative to the storage root using forward slashes.
    /// </summary>
    Task<StoredCheckImagePaths> SaveAsync(
        int siteId,
        string propertyLocationKey,
        Guid submissionGuid,
        byte[] frontTiff,
        byte[] rearTiff,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the submission folder after a failed database insert (best-effort).</summary>
    Task TryDeleteAsync(StoredCheckImagePaths paths, CancellationToken cancellationToken = default);
}
