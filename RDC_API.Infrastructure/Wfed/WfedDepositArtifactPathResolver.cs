using Microsoft.Extensions.Options;
using RDC_API.Application.Wfed.Building;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>Combines optional root path with artifact relative paths for upload clients.</summary>
public sealed class WfedDepositArtifactPathResolver : IWfedDepositArtifactPathResolver
{
    private readonly IOptions<WfedDepositFileStorageOptions> _options;

    public WfedDepositArtifactPathResolver(IOptions<WfedDepositFileStorageOptions> options) => _options = options;

    /// <inheritdoc />
    public IReadOnlyList<string> ToAbsolutePaths(WfedDepositFileBuildResult buildResult)
    {
        var root = _options.Value.BuildOutputRoot?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (string.IsNullOrEmpty(root))
            return buildResult.Files.Select(f => f.ContentRootRelativePath).ToList();

        return buildResult.Files.Select(f => Path.Combine(root, f.ContentRootRelativePath)).ToList();
    }
}
