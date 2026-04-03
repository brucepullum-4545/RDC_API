using RDC_API.Application.Wfed.Batch;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>
/// No persistent audit sink. Replace with SQL or operational store so outbound files are traceable in production.
/// </summary>
public sealed class NoOpWfedOutboundTransmissionLogRepository : IWfedOutboundTransmissionLogRepository
{
    /// <inheritdoc />
    public Task AppendAsync(WfedOutboundTransmissionLogEntry entry, CancellationToken cancellationToken)
    {
        _ = entry;
        _ = cancellationToken;
        return Task.CompletedTask;
    }
}
