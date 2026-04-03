using System.Globalization;
using RDC_API.Application.CheckCapture;

namespace RDC_API.Infrastructure.CheckCapture;

/// <summary>
/// Writes WFED Appendix B TIFF files under <see cref="RdcApplicationSettings.FileStorageRootPath"/> from the database.
/// </summary>
public sealed class LocalFileShareCheckImageStorage : ICheckImageStorage
{
    private readonly IRdcApplicationSettingsRepository _applicationSettings;
    private string? _rootFullPath;

    public LocalFileShareCheckImageStorage(IRdcApplicationSettingsRepository applicationSettings)
    {
        _applicationSettings = applicationSettings;
    }

    /// <inheritdoc />
    public async Task<StoredCheckImagePaths> SaveAsync(
        int siteId,
        string propertyLocationKey,
        Guid submissionGuid,
        byte[] frontTiff,
        byte[] rearTiff,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(frontTiff);
        ArgumentNullException.ThrowIfNull(rearTiff);

        var root = await GetRootFullPathAsync(cancellationToken).ConfigureAwait(false);

        var safeKey = SanitizePropertyKey(propertyLocationKey);
        var folderRelative =
            $"properties/{siteId.ToString(CultureInfo.InvariantCulture)}/{safeKey}/{submissionGuid:N}";
        var frontRelative = $"{folderRelative}/front.tif";
        var rearRelative = $"{folderRelative}/rear.tif";

        var directoryFull = Path.Combine(root, folderRelative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(directoryFull);

        var frontFull = Path.Combine(directoryFull, "front.tif");
        var rearFull = Path.Combine(directoryFull, "rear.tif");

        try
        {
            await File.WriteAllBytesAsync(frontFull, frontTiff, cancellationToken).ConfigureAwait(false);
            await File.WriteAllBytesAsync(rearFull, rearTiff, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            TryDeleteDirectory(directoryFull);
            throw;
        }

        return new StoredCheckImagePaths(frontRelative, rearRelative);
    }

    /// <inheritdoc />
    public async Task TryDeleteAsync(StoredCheckImagePaths paths, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string root;
        try
        {
            root = await GetRootFullPathAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            return;
        }

        var frontFull = Path.Combine(root, paths.RelativeFrontPath.Replace('/', Path.DirectorySeparatorChar));
        var dir = Path.GetDirectoryName(frontFull);
        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
        {
            try
            {
                Directory.Delete(dir, recursive: true);
            }
            catch
            {
                // best-effort cleanup
            }
        }
    }

    private async Task<string> GetRootFullPathAsync(CancellationToken cancellationToken)
    {
        if (_rootFullPath is not null)
            return _rootFullPath;

        var settings = await _applicationSettings.GetAsync(cancellationToken).ConfigureAwait(false);
        var raw = settings?.FileStorageRootPath?.Trim();
        if (string.IsNullOrEmpty(raw))
        {
            throw new InvalidOperationException(
                "FileStorageRootPath is not configured. Set dbo.RdcApplicationSettings.FileStorageRootPath (id = 1) to your file server root (UNC or absolute path).");
        }

        _rootFullPath = Path.GetFullPath(raw);
        return _rootFullPath;
    }

    private static void TryDeleteDirectory(string directoryFull)
    {
        try
        {
            if (Directory.Exists(directoryFull))
                Directory.Delete(directoryFull, recursive: true);
        }
        catch
        {
            // ignored
        }
    }

    /// <summary>Produces a single path segment safe for folder names (max 80 chars).</summary>
    private static string SanitizePropertyKey(string propertyLocationKey)
    {
        var trimmed = propertyLocationKey.Trim();
        if (trimmed.Length == 0)
            return "_";

        var invalid = Path.GetInvalidFileNameChars().Concat(Path.GetInvalidPathChars()).ToHashSet();
        var chars = trimmed.Select(c => invalid.Contains(c) ? '_' : c).Take(80).ToArray();
        return new string(chars).Trim('_');
    }
}
