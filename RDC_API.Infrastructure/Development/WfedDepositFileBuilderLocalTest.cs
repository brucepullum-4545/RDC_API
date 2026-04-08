using Ardalis.Result;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RDC_API.Application.Wfed.Batch;
using RDC_API.Application.Wfed.Building;
using RDC_API.Infrastructure.Wfed.TestTransmission;

namespace RDC_API.Infrastructure.Development;

/// <summary>
/// Builds one validated WFED proprietary deposit file for the entire batch (all queued rows) using
/// <see cref="WfedMinimalIclFileBuilder.BuildNightlyCombined"/> and on-disk TIFFs from LOCALTEST TIFFDATA.
/// </summary>
public sealed class WfedDepositFileBuilderLocalTest : IWfedDepositFileBuilder
{
    private readonly IWfedQueuedDepositRepository _queuedDeposits;
    private readonly LocalTestSessionPaths _paths;
    private readonly IOptions<WfedDepositFileStorageOptions> _fileStorageOptions;
    private readonly ILogger<WfedDepositFileBuilderLocalTest> _logger;

    public WfedDepositFileBuilderLocalTest(
        IWfedQueuedDepositRepository queuedDeposits,
        LocalTestSessionPaths paths,
        IOptions<WfedDepositFileStorageOptions> fileStorageOptions,
        ILogger<WfedDepositFileBuilderLocalTest> logger)
    {
        _queuedDeposits = queuedDeposits;
        _paths = paths;
        _fileStorageOptions = fileStorageOptions;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<WfedDepositFileBuildResult>> BuildAsync(
        WfedDepositFileBuildRequest request,
        CancellationToken cancellationToken)
    {
        var details = await _queuedDeposits
            .GetDetailsByIdsAsync(request.RdcCheckDepositIds, cancellationToken)
            .ConfigureAwait(false);
        if (details.Count != request.RdcCheckDepositIds.Count)
        {
            return Result<WfedDepositFileBuildResult>.Error(
                "One or more RdcCheckDeposit rows were not found for the requested batch.");
        }

        var root = _fileStorageOptions.Value.BuildOutputRoot?.Trim();
        if (string.IsNullOrEmpty(root))
        {
            return Result<WfedDepositFileBuildResult>.Error(
                "Wfed:DepositFiles:BuildOutputRoot is not set (expected LOCALTEST TRANSMITDATA/build when DevLocal flags are on).");
        }

        root = Path.GetFullPath(root);
        var batchFolder = Path.Combine(root, request.BatchCorrelationId.ToString("N"));
        Directory.CreateDirectory(batchFolder);

        var slices = new List<(WfedQueuedDepositDetail Detail, byte[] Front, byte[] Rear)>();
        foreach (var d in details)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var frontFull = Path.Combine(_paths.TiffDataDirectory, d.FrontImageStoredPath.Replace('/', Path.DirectorySeparatorChar));
            var rearFull = Path.Combine(_paths.TiffDataDirectory, d.RearImageStoredPath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(frontFull) || !File.Exists(rearFull))
            {
                return Result<WfedDepositFileBuildResult>.Error(
                    $"LOCALTEST TIFFDATA image file missing for RdcCheckDepositId {d.RdcCheckDepositId} (expected under {frontFull}).");
            }

            var front = await File.ReadAllBytesAsync(frontFull, cancellationToken).ConfigureAwait(false);
            var rear = await File.ReadAllBytesAsync(rearFull, cancellationToken).ConfigureAwait(false);
            slices.Add((d, front, rear));
        }

        var combined = WfedMinimalIclFileBuilder.BuildNightlyCombined(slices, request.BankingDate);
        var fileName = $"wfed-nightly-{request.BankingDate:yyyyMMdd}-{request.BatchCorrelationId:N}.icl";
        var relative = $"{request.BatchCorrelationId:N}/{fileName}";
        var absolute = Path.Combine(batchFolder, fileName);
        await File.WriteAllBytesAsync(absolute, combined, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation(
            "Dev WFED build: wrote combined nightly file {Bytes} bytes, {Count} deposits, at {Path}",
            combined.Length,
            slices.Count,
            absolute);

        var artifacts = new List<WfedDepositFileArtifact>
        {
            new(fileName, relative, combined.Length),
        };

        return Result.Success(new WfedDepositFileBuildResult(artifacts));
    }
}
