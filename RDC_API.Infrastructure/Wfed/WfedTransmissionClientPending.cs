using Ardalis.Result;
using RDC_API.Application.Wfed.Transmission;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>
/// Interim implementation until SAFE (or bank-agreed) transport is configured and certified.
/// </summary>
public sealed class WfedTransmissionClientPending : IWfedTransmissionClient
{
    /// <inheritdoc />
    public Task<Result<WfedTransmissionResult>> UploadAsync(
        WfedTransmissionRequest request,
        CancellationToken cancellationToken)
    {
        _ = request;
        _ = cancellationToken;
        return Task.FromResult(
            Result<WfedTransmissionResult>.Error(
                "WFED transmission is not configured; implement IWfedTransmissionClient for the production SAFE (or agreed) endpoint."));
    }
}
