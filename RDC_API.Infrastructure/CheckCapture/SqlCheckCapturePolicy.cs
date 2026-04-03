using Microsoft.Extensions.Logging;
using RDC_API.Application.CheckCapture;

namespace RDC_API.Infrastructure.CheckCapture;

/// <summary>
/// Caches <see cref="CheckCaptureOptions"/> per request scope after first load from the database.
/// </summary>
public sealed class SqlCheckCapturePolicy : ICheckCapturePolicy
{
    private readonly IRdcApplicationSettingsRepository _repository;
    private readonly ILogger<SqlCheckCapturePolicy> _logger;
    private CheckCaptureOptions? _cached;

    public SqlCheckCapturePolicy(
        IRdcApplicationSettingsRepository repository,
        ILogger<SqlCheckCapturePolicy> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<CheckCaptureOptions> GetAsync(CancellationToken cancellationToken = default)
    {
        if (_cached is not null)
            return _cached;

        var row = await _repository.GetAsync(cancellationToken).ConfigureAwait(false);
        _cached = row?.ToCheckCaptureOptions() ?? CheckCaptureOptions.WfedDefaults;
        if (row is null)
            _logger.LogInformation("Using built-in WFED default check capture limits (RdcApplicationSettings row missing).");

        return _cached;
    }
}
