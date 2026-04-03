using System.Globalization;
using RDC_API.Application.CheckCapture;

namespace RDC_API.Infrastructure.Development;

/// <summary>TIFF storage under <see cref="LocalTestSessionPaths.TiffDataDirectory"/> (relative paths match production layout).</summary>
public sealed class DevLocalCheckImageStorage : ICheckImageStorage
{
    private readonly LocalTestSessionPaths _paths;

    public DevLocalCheckImageStorage(LocalTestSessionPaths paths) => _paths = paths;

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

        var root = _paths.TiffDataDirectory;
        Directory.CreateDirectory(root);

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
    public Task TryDeleteAsync(StoredCheckImagePaths paths, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var frontFull = Path.Combine(_paths.TiffDataDirectory, paths.RelativeFrontPath.Replace('/', Path.DirectorySeparatorChar));
        var dir = Path.GetDirectoryName(frontFull);
        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
        {
            try
            {
                Directory.Delete(dir, recursive: true);
            }
            catch
            {
                // best-effort
            }
        }

        return Task.CompletedTask;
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
