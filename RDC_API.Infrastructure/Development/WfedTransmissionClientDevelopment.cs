using System.Text;
using System.Text.Json;
using Ardalis.Result;
using RDC_API.Application.Wfed.Transmission;

namespace RDC_API.Infrastructure.Development;

/// <summary>
/// Does not upload to Wells Fargo — copies built ICL files under TRANSMITDATA and writes expanded artifacts under EXPANDEDDATA.
/// </summary>
public sealed class WfedTransmissionClientDevelopment : IWfedTransmissionClient
{
    private static readonly JsonSerializerOptions JsonPretty = new() { WriteIndented = true };

    private readonly LocalTestSessionPaths _paths;
    private readonly LocalDepositJsonStore _store;

    public WfedTransmissionClientDevelopment(LocalTestSessionPaths paths, LocalDepositJsonStore store)
    {
        _paths = paths;
        _store = store;
    }

    /// <inheritdoc />
    public async Task<Result<WfedTransmissionResult>> UploadAsync(
        WfedTransmissionRequest request,
        CancellationToken cancellationToken)
    {
        var transmitBatchDir = Path.Combine(_paths.TransmitDataDirectory, request.BatchCorrelationId.ToString("N"));
        Directory.CreateDirectory(transmitBatchDir);
        var expandedBatchDir = Path.Combine(_paths.ExpandedDataDirectory, request.BatchCorrelationId.ToString("N"));
        Directory.CreateDirectory(expandedBatchDir);

        var deposits = await _store
            .GetByBatchCorrelationIdAsync(request.BatchCorrelationId, cancellationToken)
            .ConfigureAwait(false);

        await File.WriteAllTextAsync(
            Path.Combine(expandedBatchDir, "deposits-manifest.json"),
            JsonSerializer.Serialize(deposits, JsonPretty),
            Encoding.UTF8,
            cancellationToken).ConfigureAwait(false);

        var tiffDir = Path.Combine(expandedBatchDir, "tiffs");
        Directory.CreateDirectory(tiffDir);
        foreach (var d in deposits)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var frontSrc = Path.Combine(_paths.TiffDataDirectory, d.FrontImageStoredPath.Replace('/', Path.DirectorySeparatorChar));
            var rearSrc = Path.Combine(_paths.TiffDataDirectory, d.RearImageStoredPath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(frontSrc))
            {
                File.Copy(
                    frontSrc,
                    Path.Combine(tiffDir, $"deposit-{d.RdcCheckDepositID}-front.tif"),
                    overwrite: true);
            }

            if (File.Exists(rearSrc))
            {
                File.Copy(
                    rearSrc,
                    Path.Combine(tiffDir, $"deposit-{d.RdcCheckDepositID}-rear.tif"),
                    overwrite: true);
            }
        }

        var n = 0;
        foreach (var src in request.LocalFilePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(src) || !File.Exists(src))
                continue;

            var name = Path.GetFileName(src);
            File.Copy(src, Path.Combine(transmitBatchDir, name), overwrite: true);
            WfedIclExpandedLayoutWriter.Write(Path.Combine(expandedBatchDir, Path.GetFileNameWithoutExtension(name) + "-layout"), src);
            n++;
        }

        return Result.Success(
            new WfedTransmissionResult(
                RemoteFileName: n > 0 ? string.Join(',', request.LocalFilePaths.Select(Path.GetFileName)) : "none",
                CorrelationId: request.BatchCorrelationId.ToString("N"),
                CompletedAtUtc: DateTimeOffset.UtcNow));
    }
}
