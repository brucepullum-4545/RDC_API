using Ardalis.Result;

namespace RDC_API.Application.CheckCapture;

internal static class ValidationErrors
{
    public static ValidationError Field(string identifier, string message) =>
        new(identifier, identifier, message, ValidationSeverity.Error);
}
