using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RDC_API.Application.Wfed.Batch;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>Runs nightly WFED cutoff at <see cref="WfedScheduledCutoffOptions.LocalTimeOfDay"/> in <see cref="WfedScheduledCutoffOptions.TimeZoneId"/>.</summary>
public sealed class WfedCutoffScheduledWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<WfedScheduledCutoffOptions> _options;
    private readonly IWfedCutoffScheduleState _scheduleState;
    private readonly IWfedCutoffScheduleCalculator _scheduleCalculator;
    private readonly ILogger<WfedCutoffScheduledWorker> _logger;

    public WfedCutoffScheduledWorker(
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<WfedScheduledCutoffOptions> options,
        IWfedCutoffScheduleState scheduleState,
        IWfedCutoffScheduleCalculator scheduleCalculator,
        ILogger<WfedCutoffScheduledWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _scheduleState = scheduleState;
        _scheduleCalculator = scheduleCalculator;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("WFED scheduled worker started.");
        while (!stoppingToken.IsCancellationRequested)
        {
            var opts = _options.CurrentValue;
            if (!opts.Enabled)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                continue;
            }

            var next = _scheduleCalculator.GetNextScheduledRunUtc(opts);
            if (next is null)
            {
                _logger.LogWarning(
                    "WFED scheduled cutoff is enabled but next run could not be computed (check {TimeZoneId} and {LocalTimeOfDay}).",
                    opts.TimeZoneId,
                    opts.LocalTimeOfDay);
                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                continue;
            }

            var delay = next.Value - DateTimeOffset.UtcNow;
            if (delay < TimeSpan.Zero)
                delay = TimeSpan.Zero;

            try
            {
                await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (!_options.CurrentValue.Enabled)
                continue;

            var bankingDate = _scheduleCalculator.GetDefaultBankingDate(_options.CurrentValue.TimeZoneId);
            var dryRun = _options.CurrentValue.ScheduledDryRun;

            _logger.LogInformation(
                "WFED scheduled run starting; BankingDate={BankingDate}; DryRun={DryRun}; TimeZone={TimeZoneId}; LocalTimeOfDay={LocalTimeOfDay}",
                bankingDate,
                dryRun,
                _options.CurrentValue.TimeZoneId,
                _options.CurrentValue.LocalTimeOfDay);

            _scheduleState.RecordRunStarted("Scheduled", bankingDate);
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var orchestrator = scope.ServiceProvider.GetRequiredService<IWfedCutoffBatchOrchestrator>();
                var result = await orchestrator
                    .RunAsync(new WfedCutoffRequest(bankingDate, dryRun), stoppingToken)
                    .ConfigureAwait(false);

                if (result.IsSuccess)
                {
                    var msg = result.Value.Message;
                    _scheduleState.RecordRunCompleted(true, msg);
                    _logger.LogInformation("WFED scheduled cutoff completed for {BankingDate}: {Message}", bankingDate, msg);
                }
                else
                {
                    var err = string.Join("; ", result.Errors);
                    _scheduleState.RecordRunCompleted(false, err);
                    _logger.LogWarning("WFED scheduled cutoff failed for {BankingDate}: {Errors}", bankingDate, err);
                }
            }
            catch (Exception ex)
            {
                _scheduleState.RecordRunCompleted(false, ex.Message);
                _logger.LogError(ex, "WFED scheduled cutoff threw for {BankingDate}", bankingDate);
            }
        }
        _logger.LogInformation("WFED scheduled worker stopped.");
    }
}
