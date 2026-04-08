using System.Linq;
using Ardalis.Result;
using Microsoft.Extensions.Logging;
using RDC_API.Application.DepositProviders;
using RDC_API.Application.Wfed.Building;
using RDC_API.Application.Wfed.Logging;
using RDC_API.Application.Wfed.Transmission;
using RDC_API.Application.Wfed.Validation;

namespace RDC_API.Application.Wfed.Batch;

/// <summary>
/// Cutoff pipeline: load queue → lifecycle → build → preflight validate → transmit → deposited → audit.
/// When <see cref="WfedCutoffRequest.DryRun"/> is true, returns queued counts only (no build, transmit, or status updates).
/// Bank-specific file and transport types are registered for <see cref="IRdcDepositBankProvider"/> (Wells Fargo WFED only in this phase).
/// </summary>
public sealed class WfedCutoffBatchOrchestrator : IWfedCutoffBatchOrchestrator
{
    private readonly IRdcDepositBankProvider _bankProvider;
    private readonly IWfedQueuedDepositRepository _queuedDeposits;
    private readonly IWfedDepositLifecycleRepository _lifecycle;
    private readonly IWfedDepositFileBuilder _fileBuilder;
    private readonly IWfedDepositFileValidator _fileValidator;
    private readonly IWfedTransmissionClient _transmissionClient;
    private readonly IWfedDepositArtifactPathResolver _artifactPaths;
    private readonly IWfedOutboundTransmissionLogRepository _outboundLog;
    private readonly ILogger<WfedCutoffBatchOrchestrator> _logger;

    public WfedCutoffBatchOrchestrator(
        IRdcDepositBankProvider bankProvider,
        IWfedQueuedDepositRepository queuedDeposits,
        IWfedDepositLifecycleRepository lifecycle,
        IWfedDepositFileBuilder fileBuilder,
        IWfedDepositFileValidator fileValidator,
        IWfedTransmissionClient transmissionClient,
        IWfedDepositArtifactPathResolver artifactPaths,
        IWfedOutboundTransmissionLogRepository outboundLog,
        ILogger<WfedCutoffBatchOrchestrator> logger)
    {
        _bankProvider = bankProvider;
        _queuedDeposits = queuedDeposits;
        _lifecycle = lifecycle;
        _fileBuilder = fileBuilder;
        _fileValidator = fileValidator;
        _transmissionClient = transmissionClient;
        _artifactPaths = artifactPaths;
        _outboundLog = outboundLog;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<WfedCutoffBatchResult>> RunAsync(WfedCutoffRequest request, CancellationToken cancellationToken)
    {
        var batchCorrelationId = Guid.NewGuid();
        using (_logger.BeginWfedPipelineScope(
                   batchId: $"cutoff-{request.BankingDate:yyyyMMdd}",
                   bankingDate: request.BankingDate,
                   bankProviderKey: _bankProvider.ProviderKey,
                   bankProviderName: _bankProvider.DisplayName))
        {
            _logger.LogInformation(
                "WFED batch started. BankingDate={BankingDate}; DryRun={DryRun}; BatchCorrelationId={BatchCorrelationId}",
                request.BankingDate,
                request.DryRun,
                batchCorrelationId);

            _logger.LogInformation("WFED step start: LoadQueuedDeposits");
            var queued = await _queuedDeposits.GetQueuedForBankingDayAsync(request.BankingDate, cancellationToken);
            _logger.LogInformation("WFED step success: LoadQueuedDeposits; QueuedCount={QueuedCount}", queued.Count);
            if (queued.Count == 0)
            {
                _logger.LogInformation("WFED batch completed with no work items.");
                return Result.Success(new WfedCutoffBatchResult(
                    batchCorrelationId,
                    Array.Empty<string>(),
                    0,
                    "No queued deposits for this banking date."));
            }

            var ids = queued.Select(q => q.RdcCheckDepositId).ToArray();

            if (request.DryRun)
            {
                _logger.LogInformation(
                    "WFED cutoff preview: {QueuedCount} queued deposits for banking date (no build, transmission, or status changes).",
                    ids.Length);
                return Result.Success(new WfedCutoffBatchResult(
                    batchCorrelationId,
                    Array.Empty<string>(),
                    ids.Length,
                    "Preview run — queued count only; file build, validation, transmission, and status updates were not invoked."));
            }

            _logger.LogInformation("WFED step start: TransitionToProcessing; ItemCount={ItemCount}", ids.Length);
            var mark = await _lifecycle.TransitionToProcessingAsync(ids, batchCorrelationId, cancellationToken);
            if (!mark.IsSuccess)
            {
                _logger.LogWarning(
                    "WFED step failed: TransitionToProcessing; Errors={Errors}",
                    string.Join("; ", mark.Errors));
                return Result<WfedCutoffBatchResult>.Error(string.Join("; ", mark.Errors));
            }
            _logger.LogInformation("WFED step success: TransitionToProcessing");

            var buildRequest = new WfedDepositFileBuildRequest(request.BankingDate, batchCorrelationId, ids);
            _logger.LogInformation("WFED step start: BuildDepositFile");
            var build = await _fileBuilder.BuildAsync(buildRequest, cancellationToken);
            if (!build.IsSuccess)
            {
                _logger.LogWarning("WFED step failed: BuildDepositFile; Errors={Errors}", string.Join("; ", build.Errors));
                await TryRevertAsync(ids, cancellationToken);
                return Result<WfedCutoffBatchResult>.Error(string.Join("; ", build.Errors));
            }
            _logger.LogInformation(
                "WFED step success: BuildDepositFile; OutputFileCount={OutputFileCount}",
                build.Value.Files.Count);

            _logger.LogInformation("WFED step start: ValidateDepositFile");
            var validate = await _fileValidator.ValidateAsync(
                new WfedDepositFileValidationContext(build.Value),
                cancellationToken);
            if (!validate.IsSuccess)
            {
                _logger.LogWarning("WFED step failed: ValidateDepositFile; Errors={Errors}", string.Join("; ", validate.Errors));
                await TryRevertAsync(ids, cancellationToken);
                return Result<WfedCutoffBatchResult>.Error(string.Join("; ", validate.Errors));
            }
            _logger.LogInformation("WFED step success: ValidateDepositFile");

            var fileNames = build.Value.Files.Select(f => f.FileName).ToList();
            var absolutePaths = _artifactPaths.ToAbsolutePaths(build.Value);
            _logger.LogInformation("WFED step start: UploadDepositFile; FileCount={FileCount}", absolutePaths.Count);
            var transmit = await _transmissionClient.UploadAsync(
                new WfedTransmissionRequest(batchCorrelationId, absolutePaths, UseProductionEndpoint: false),
                cancellationToken);
            if (!transmit.IsSuccess)
            {
                _logger.LogWarning("WFED step failed: UploadDepositFile; Errors={Errors}", string.Join("; ", transmit.Errors));
                await TryRevertAsync(ids, cancellationToken);
                return Result<WfedCutoffBatchResult>.Error(string.Join("; ", transmit.Errors));
            }
            _logger.LogInformation("WFED step success: UploadDepositFile");

            _logger.LogInformation("WFED step start: TransitionToDeposited");
            var deposited = await _lifecycle.TransitionToDepositedAsync(ids, cancellationToken);
            if (!deposited.IsSuccess)
            {
                _logger.LogWarning(
                    "Transmission reported success but TransitionToDeposited failed; manual reconciliation may be required.");
                return Result<WfedCutoffBatchResult>.Error(string.Join("; ", deposited.Errors));
            }
            _logger.LogInformation("WFED step success: TransitionToDeposited");

            var completedAt = transmit.Value.CompletedAtUtc;
            _logger.LogInformation("WFED step start: AppendTransmissionAuditLog; FileCount={FileCount}", build.Value.Files.Count);
            foreach (var file in build.Value.Files)
            {
                await _outboundLog.AppendAsync(
                    new WfedOutboundTransmissionLogEntry(
                        batchCorrelationId,
                        request.BankingDate,
                        file.FileName,
                        file.ApproximateSizeBytes,
                        completedAt,
                        Success: true),
                    cancellationToken);
            }
            _logger.LogInformation("WFED step success: AppendTransmissionAuditLog");

            _logger.LogInformation(
                "WFED batch completed successfully. BatchCorrelationId={BatchCorrelationId}; ItemCount={ItemCount}; FileCount={FileCount}",
                batchCorrelationId,
                ids.Length,
                fileNames.Count);

            return Result.Success(new WfedCutoffBatchResult(
                batchCorrelationId,
                fileNames,
                ids.Length,
                "Cutoff batch completed."));
        }
    }

    private async Task TryRevertAsync(IReadOnlyList<long> ids, CancellationToken cancellationToken)
    {
        _logger.LogInformation("WFED compensation step start: RevertToQueued; ItemCount={ItemCount}", ids.Count);
        var r = await _lifecycle.RevertToQueuedAsync(ids, cancellationToken);
        if (!r.IsSuccess)
            _logger.LogWarning("Could not revert deposits to Queued after pipeline failure.");
        else
            _logger.LogInformation("WFED compensation step success: RevertToQueued");
    }
}
