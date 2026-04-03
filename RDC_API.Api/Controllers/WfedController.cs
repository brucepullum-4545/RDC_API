using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using RDC_API.Api.Models;
using RDC_API.Application.Wfed.Batch;
using RDC_API.Application.Wfed.Confirmation;

namespace RDC_API.Api.Controllers;

/// <summary>
/// Wells Fargo Electronic Deposit (WFED) operations: nightly cutoff batch and confirmation ingestion.
/// Byte-level record layout stays in Application/Infrastructure — controllers stay thin.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/wfed")]
public sealed class WfedController : BaseController
{
    private readonly IWfedCutoffBatchOrchestrator _cutoffOrchestrator;
    private readonly IWfedConfirmationIngestionService _confirmationIngestion;
    private readonly IWfedCutoffScheduleState _scheduleState;
    private readonly IWfedCutoffScheduleCalculator _scheduleCalculator;
    private readonly IOptions<WfedScheduledCutoffOptions> _scheduledCutoffOptions;

    public WfedController(
        IWfedCutoffBatchOrchestrator cutoffOrchestrator,
        IWfedConfirmationIngestionService confirmationIngestion,
        IWfedCutoffScheduleState scheduleState,
        IWfedCutoffScheduleCalculator scheduleCalculator,
        IOptions<WfedScheduledCutoffOptions> scheduledCutoffOptions)
    {
        _cutoffOrchestrator = cutoffOrchestrator;
        _confirmationIngestion = confirmationIngestion;
        _scheduleState = scheduleState;
        _scheduleCalculator = scheduleCalculator;
        _scheduledCutoffOptions = scheduledCutoffOptions;
    }

    /// <summary>
    /// Scheduled cutoff configuration, last run (scheduled or manual), and next wall-clock run in UTC.
    /// </summary>
    [HttpGet("cutoff/schedule")]
    [ProducesResponseType(typeof(WfedCutoffScheduleResponse), StatusCodes.Status200OK)]
    public ActionResult<WfedCutoffScheduleResponse> GetCutoffSchedule()
    {
        var opts = _scheduledCutoffOptions.Value;
        var next = _scheduleCalculator.GetNextScheduledRunUtc(opts);
        var last = _scheduleState.LastRun;
        return Ok(new WfedCutoffScheduleResponse
        {
            Enabled = opts.Enabled,
            TimeZoneId = opts.TimeZoneId,
            LocalTimeOfDay = opts.LocalTimeOfDay,
            ScheduledDryRun = opts.ScheduledDryRun,
            NextScheduledRunUtc = next,
            LastRun = last is null
                ? null
                : new WfedCutoffLastRunDto
                {
                    StartedUtc = last.StartedUtc,
                    CompletedUtc = last.CompletedUtc,
                    BankingDate = last.BankingDate,
                    Succeeded = last.Succeeded,
                    Summary = last.Summary,
                    Trigger = last.Trigger
                }
        });
    }

    /// <summary>
    /// Runs the daily cutoff pipeline (select queued → build WFED file(s) → preflight validate → transmit).
    /// </summary>
    [HttpPost("cutoff/run")]
    [HttpPost("run")]
    [ProducesResponseType(typeof(WfedCutoffBatchResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WfedCutoffBatchResult>> RunCutoffAsync(
        [FromBody] WfedCutoffRunRequest request,
        CancellationToken cancellationToken)
    {
        var tz = _scheduledCutoffOptions.Value.TimeZoneId;
        var bankingDate = request.BankingDate ?? _scheduleCalculator.GetDefaultBankingDate(tz);
        var appRequest = new WfedCutoffRequest(bankingDate, request.DryRun);

        _scheduleState.RecordRunStarted("Manual", bankingDate);
        var result = await _cutoffOrchestrator.RunAsync(appRequest, cancellationToken);
        if (result.IsSuccess)
            _scheduleState.RecordRunCompleted(true, result.Value.Message);
        else
            _scheduleState.RecordRunCompleted(false, string.Join("; ", result.Errors));

        return HandleResult(result);
    }

    /// <summary>
    /// Accepts a confirmation file from the bank feed and updates deposit status per WFED Appendix C.
    /// </summary>
    [HttpPost("confirmation/ingest")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(50_000_000)]
    [ProducesResponseType(typeof(WfedConfirmationIngestionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WfedConfirmationIngestionResult>> IngestConfirmationAsync(
        [FromForm] WfedConfirmationIngestFormModel form,
        CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
            return BadRequest(new[] { new { field = nameof(form.File), error = "Confirmation file is required." } });

        await using var stream = form.File.OpenReadStream();
        var request = new WfedConfirmationIngestionRequest(form.File.FileName, stream, form.FromProductionFeed);
        var result = await _confirmationIngestion.IngestAsync(request, cancellationToken);
        return HandleResult(result);
    }
}
