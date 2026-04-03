using Ardalis.Result;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RDC_API.Application.Wfed.Batch;
using RDC_API.Application.Wfed.Building;
using RDC_API.Infrastructure.Wfed.TestTransmission;

namespace RDC_API.Infrastructure.Development;

/// <summary>
/// Builds one validated WFED proprietary deposit file per queued row using <see cref="WfedMinimalIclFileBuilder"/> and on-disk TIFFs from LOCALTEST TIFFDATA.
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

        var artifacts = new List<WfedDepositFileArtifact>();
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
            var bytes = WfedMinimalIclFileBuilder.Build(front, rear, request.BankingDate);
            var fileName = $"wfed-deposit-{d.RdcCheckDepositId}-{request.BankingDate:yyyyMMdd}.icl";
            var relative = $"{request.BatchCorrelationId:N}/{fileName}";
            var absolute = Path.Combine(batchFolder, fileName);
            await File.WriteAllBytesAsync(absolute, bytes, cancellationToken).ConfigureAwait(false);
            artifacts.Add(new WfedDepositFileArtifact(fileName, relative, bytes.Length));
            _logger.LogInformation(
                "Dev WFED build: wrote {Bytes} bytes for RdcCheckDepositId {Id} at {Path}",
                bytes.Length,
                d.RdcCheckDepositId,
                absolute);
        }

        return Result.Success(new WfedDepositFileBuildResult(artifacts));
    }
}
