using Ardalis.Result;
using Microsoft.AspNetCore.Mvc;

namespace RDC_API.Api.Controllers;

/// <summary>
/// Shared helpers for translating <see cref="Result"/> into HTTP responses.
/// </summary>
public abstract class BaseController : ControllerBase
{
    /// <summary>
    /// Translates an Ardalis <see cref="Result{T}"/> into an HTTP response.
    /// </summary>
    protected ActionResult<T> HandleResult<T>(Result<T> result)
    {
        if (result.IsSuccess)
            return Ok(result.Value);

        return result.Status switch
        {
            ResultStatus.Invalid => BadRequest(result.ValidationErrors),
            ResultStatus.NotFound => NotFound(),
            ResultStatus.Unauthorized => Unauthorized(),
            ResultStatus.Conflict => Conflict(result.Errors),
            _ => Problem(
                detail: string.Join("; ", result.Errors),
                statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    /// <summary>Translates a non-generic <see cref="Result"/> (e.g. validation-only).</summary>
    protected IActionResult HandleResult(Result result)
    {
        if (result.IsSuccess)
            return Ok();

        return result.Status switch
        {
            ResultStatus.Invalid => BadRequest(result.ValidationErrors),
            ResultStatus.NotFound => NotFound(),
            ResultStatus.Unauthorized => Unauthorized(),
            ResultStatus.Conflict => Conflict(result.Errors),
            _ => Problem(
                detail: string.Join("; ", result.Errors),
                statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}
