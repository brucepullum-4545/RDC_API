namespace RDC_API.Application.Wfed.Batch;

/// <summary>
/// Persists outbound file/transmission audit (implement against SQL or ops store; replace no-op for production).
/// </summary>
public interface IWfedOutboundTransmissionLogRepository
{
    Task AppendAsync(WfedOutboundTransmissionLogEntry entry, CancellationToken cancellationToken);
}
