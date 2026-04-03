using System.Globalization;
using Ardalis.Result;
using RDC_API.Application.Wfed.Validation;

namespace RDC_API.Application.CheckCapture;

public static class MicrCaptureValidator
{
    private const decimal DefaultMaxWfedCheckAmount = 99_999_999.99m;

    /// <param name="maxCheckAmount">From <c>RdcApplicationSettings.MaxCheckAmount</c>; defaults to WFED ceiling.</param>
    public static Result Validate(MicrCaptureData micr, decimal? maxCheckAmount = null)
    {
        var errors = new List<ValidationError>();
        var maxAmount = maxCheckAmount ?? DefaultMaxWfedCheckAmount;

        if (string.IsNullOrWhiteSpace(micr.RoutingNumber))
            errors.Add(ValidationErrors.Field(nameof(micr.RoutingNumber), "Routing number is required."));
        else if (!IsNineDigitRouting(micr.RoutingNumber))
            errors.Add(ValidationErrors.Field(nameof(micr.RoutingNumber), "Routing number must be exactly 9 digits."));

        if (string.IsNullOrWhiteSpace(micr.AccountNumber))
            errors.Add(ValidationErrors.Field(nameof(micr.AccountNumber), "Account number is required."));

        if (string.IsNullOrWhiteSpace(micr.CheckNumber))
            errors.Add(ValidationErrors.Field(nameof(micr.CheckNumber), "Check (serial) number is required."));

        if (micr.Amount <= 0)
            errors.Add(ValidationErrors.Field(nameof(micr.Amount), "Check amount must be greater than zero."));

        if (micr.Amount > maxAmount)
            errors.Add(ValidationErrors.Field(nameof(micr.Amount), "Check amount exceeds WFED eligibility limit."));

        if (micr.ExternalProcessingCode is { Length: > 0 } epc)
        {
            var trimmed = epc.Trim();
            if (trimmed.Length != 1 || (trimmed[0] != ' ' && trimmed[0] != '4'))
                errors.Add(ValidationErrors.Field(
                    nameof(micr.ExternalProcessingCode),
                    "External processing code (EPC) must be blank or 4 for WFED eligibility."));
        }

        var noAsterisk = WfedMicrFieldRules.ValidateNoAsteriskInMicrFields(
            auxiliaryOnUs: string.Empty,
            onUsField: micr.AccountNumber,
            routingDigits: micr.RoutingNumber,
            checkSerial: micr.CheckNumber);
        if (noAsterisk.Status == ResultStatus.Invalid)
            errors.AddRange(noAsterisk.ValidationErrors);

        return errors.Count > 0 ? Result.Invalid(errors) : Result.Success();
    }

    private static bool IsNineDigitRouting(string value)
    {
        var digits = value.Trim();
        if (digits.Length != 9)
            return false;

        return digits.All(char.IsAsciiDigit);
    }
}
