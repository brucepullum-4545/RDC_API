using Ardalis.Result;

namespace RDC_API.Application.CheckCapture;

public interface ICheckCaptureValidationService
{
    /// <summary>
    /// Validates capture payload (MICR, TIFF/WFED Appendix B, duplicates), resolves DDA from <c>RdcPropertyDepositProfile</c>,
    /// stores images on the file server, and inserts <c>RdcCheckDeposit</c> with relative image paths.
    /// </summary>
    Task<Result<CheckCaptureAcceptedResponse>> ValidateAndRegisterAsync(
        CheckCapturePayload payload,
        CancellationToken cancellationToken);
}
