using Microsoft.Extensions.Logging;

namespace RDC_API.Application.Wfed.Logging;

/// <summary>
/// Structured logging scope for WFED cutoff / file build / transmission. Properties flow to Application Insights
/// when using the default logging pipeline (and appear as custom dimensions on traces).
/// </summary>
public static class WfedLoggerExtensions
{
    /// <summary>
    /// Adds correlation dimensions for a WFED pipeline run (batch job or manual cutoff). Dispose to end scope.
    /// </summary>
    public static IDisposable BeginWfedPipelineScope(
        this ILogger logger,
        string? correlationId = null,
        string? batchId = null,
        DateOnly? bankingDate = null,
        string? fileRunId = null,
        string? bankProviderKey = null,
        string? bankProviderName = null)
    {
        var state = new Dictionary<string, object>();
        if (!string.IsNullOrEmpty(correlationId))
            state["CorrelationId"] = correlationId;
        if (!string.IsNullOrEmpty(batchId))
            state["WfedBatchId"] = batchId;
        if (bankingDate is { } d)
            state["BankingDate"] = d.ToString("yyyy-MM-dd");
        if (!string.IsNullOrEmpty(fileRunId))
            state["WfedFileRunId"] = fileRunId;
        if (!string.IsNullOrEmpty(bankProviderKey))
            state["BankProviderKey"] = bankProviderKey;
        if (!string.IsNullOrEmpty(bankProviderName))
            state["BankProviderName"] = bankProviderName;

        if (state.Count == 0)
            return EmptyScope.Instance;

        return logger.BeginScope(state) ?? EmptyScope.Instance;
    }

    private sealed class EmptyScope : IDisposable
    {
        public static readonly EmptyScope Instance = new();
        public void Dispose()
        {
        }
    }
}
