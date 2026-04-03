using Ardalis.Result;

namespace RDC_API.Application.Wfed.Validation;

/// <summary>
/// Enforces WFED limits (e.g. type 61+25 per bundle, cash letter caps) and balancing rules before transmit.
/// </summary>
public interface IWfedDepositFileValidator
{
    Task<Result> ValidateAsync(WfedDepositFileValidationContext context, CancellationToken cancellationToken);
}
