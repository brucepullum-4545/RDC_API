using Ardalis.Result;

namespace RDC_API.Application.Wfed.Transmission;

/// <summary>
/// Uploads generated deposit file(s) to Wells Fargo (SAFE, Connect:Direct, or as agreed).
/// </summary>
public interface IWfedTransmissionClient
{
    Task<Result<WfedTransmissionResult>> UploadAsync(
        WfedTransmissionRequest request,
        CancellationToken cancellationToken);
}
