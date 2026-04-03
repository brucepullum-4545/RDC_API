using Ardalis.Result;

namespace RDC_API.Application.Wfed.Validation;

/// <summary>
/// WFED MICR transcription rules (summary — verify against WFED PDF).
/// </summary>
public static class WfedMicrFieldRules
{
    /// <summary>WFED: EPC (X9 check detail position 18 / 0-based index 17) must be space or <c>4</c> only.</summary>
    public static bool IsAllowedWfedExternalProcessingCode(char epc) =>
        epc is ' ' or '4';

    /// <summary>Reject MICR fields that contain <c>*</c> per WFED guidelines.</summary>
    public static Result ValidateNoAsteriskInMicrFields(
        string auxiliaryOnUs,
        string onUsField,
        string routingDigits,
        string checkSerial)
    {
        if (ContainsAsterisk(auxiliaryOnUs) || ContainsAsterisk(onUsField)
            || ContainsAsterisk(routingDigits) || ContainsAsterisk(checkSerial))
        {
            return Result.Invalid(new ValidationError(
                "Micr",
                "Micr",
                "MICR fields must not contain '*' for WFED.",
                ValidationSeverity.Error));
        }

        return Result.Success();
    }

    private static bool ContainsAsterisk(string? s) => s?.Contains('*', StringComparison.Ordinal) == true;
}
