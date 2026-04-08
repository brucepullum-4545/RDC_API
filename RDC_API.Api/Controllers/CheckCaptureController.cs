using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RDC_API.Api.Models;
using RDC_API.Application.CheckCapture;
using RDC_API.Application.Wfed.Images;

namespace RDC_API.Api.Controllers;

/// <summary>
/// Accepts check images and MICR data from property manager mobile clients for WFED processing.
/// Images are <c>multipart/form-data</c>. Clients may send PNG/JPEG or TIFF; the server converts non-TIFF (and non-compliant TIFF) to WFED Appendix B TIFF using the same logic as <see cref="ConvertToWfedTiffAsync"/>, then validates. Clients may alternatively call <see cref="ConvertToWfedTiffAsync"/> first and submit the returned TIFFs.
/// </summary>
[ApiController]
[Authorize]
[EnableRateLimiting("check-capture")]
[Route("api/v1/[controller]")]
public sealed class CheckCaptureController : BaseController
{
    private readonly ICheckCaptureValidationService _validationService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IWfedCheckImageToTiffConverter _checkImageToTiffConverter;
    private readonly ICheckImageFormatValidator _checkImageFormatValidator;

    public CheckCaptureController(
        ICheckCaptureValidationService validationService,
        IHttpContextAccessor httpContextAccessor,
        IWfedCheckImageToTiffConverter checkImageToTiffConverter,
        ICheckImageFormatValidator checkImageFormatValidator)
    {
        _validationService = validationService;
        _httpContextAccessor = httpContextAccessor;
        _checkImageToTiffConverter = checkImageToTiffConverter;
        _checkImageFormatValidator = checkImageFormatValidator;
    }

    /// <summary>
    /// Validates a captured check (MICR, property DDA, WFED Appendix B images). Normalizes each side to WFED TIFF when the upload is not TIFF-shaped or fails validation, then persists and enqueues. Writes TIFFs under the property tree, inserts <c>RdcCheckDeposit</c>, and registers for downstream WFED file building.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(40_000_000)]
    [ProducesResponseType(typeof(CheckCaptureAcceptedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CheckCaptureAcceptedResponse>> SubmitAsync(
        [FromForm] CheckCaptureFormModel form,
        CancellationToken cancellationToken)
    {
        if (form.FrontImage is null || form.FrontImage.Length == 0)
        {
            return BadRequest(new[] { new { field = nameof(form.FrontImage), error = "Front image file is required." } });
        }

        if (form.RearImage is null || form.RearImage.Length == 0)
        {
            return BadRequest(new[] { new { field = nameof(form.RearImage), error = "Rear image file is required." } });
        }

        if (!decimal.TryParse(form.MicrAmount, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
        {
            return BadRequest(new[] { new { field = nameof(form.MicrAmount), error = "Amount must be a valid decimal number." } });
        }

        if (!int.TryParse(form.SiteId.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var siteId))
        {
            return BadRequest(new[] { new { field = nameof(form.SiteId), error = "Site id must be a valid integer (RDC SiteID)." } });
        }

        if (!int.TryParse(form.EmployeeId.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var employeeId))
        {
            return BadRequest(new[] { new { field = nameof(form.EmployeeId), error = "Employee id must be a valid integer." } });
        }

        DateOnly? bankingDateFromClient = null;
        if (!string.IsNullOrWhiteSpace(form.BankingDate))
        {
            if (!DateOnly.TryParse(form.BankingDate.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedBankingDate))
            {
                return BadRequest(new[] { new { field = nameof(form.BankingDate), error = "BankingDate must be a valid ISO date (yyyy-MM-dd) when provided." } });
            }

            bankingDateFromClient = parsedBankingDate;
        }

        if (!int.TryParse(
                string.IsNullOrWhiteSpace(form.AccountOrderItemId) ? "0" : form.AccountOrderItemId.Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var accountOrderItemId))
        {
            return BadRequest(new[] { new { field = nameof(form.AccountOrderItemId), error = "Account order item id must be a valid integer." } });
        }

        var ip = ResolveClientIp(_httpContextAccessor.HttpContext);
        var deviceId = string.IsNullOrWhiteSpace(form.DeviceId) ? "unknown" : form.DeviceId.Trim();
        var appVersion = string.IsNullOrWhiteSpace(form.AppVersion) ? "unknown" : form.AppVersion.Trim();

        await using var frontStream = form.FrontImage.OpenReadStream();
        await using var rearStream = form.RearImage.OpenReadStream();
        using var frontMs = new MemoryStream();
        using var rearMs = new MemoryStream();
        await frontStream.CopyToAsync(frontMs, cancellationToken);
        await rearStream.CopyToAsync(rearMs, cancellationToken);

        var payload = new CheckCapturePayload
        {
            CapturedByEmployeeId = form.CapturedByEmployeeId,
            PropertyLocationId = form.PropertyLocationId,
            SiteId = siteId,
            EmployeeId = employeeId,
            AccountOrderItemId = accountOrderItemId,
            BankingDate = bankingDateFromClient,
            DeviceId = deviceId,
            AppVersion = appVersion,
            IpAddress = ip,
            ProvidedCreditAccountNumber = form.WellsFargoCreditAccountNumber,
            Micr = new MicrCaptureData
            {
                RoutingNumber = form.MicrRoutingNumber,
                AccountNumber = form.MicrAccountNumber,
                CheckNumber = form.MicrCheckNumber,
                Amount = amount,
                ExternalProcessingCode = form.MicrExternalProcessingCode
            },
            FrontImageTiff = frontMs.ToArray(),
            RearImageTiff = rearMs.ToArray()
        };

        var result = await _validationService.ValidateAndRegisterAsync(payload, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Optional: converts a PNG/JPEG (or other decodable raster) to a WFED Appendix B TIFF (CCITT G4, bi-tonal, 200 DPI) and returns the bytes for client-side preview or storage. Submitting the same bytes to <see cref="SubmitAsync"/> is supported; submit also converts when clients do not call this endpoint first.
    /// Response bytes are validated with the same rules as capture; if validation fails, <c>400</c> is returned with errors.
    /// </summary>
    [HttpPost("convert-to-wfed-tiff")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(40_000_000)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConvertToWfedTiffAsync(
        [FromForm] CheckImageConvertFormModel form,
        CancellationToken cancellationToken)
    {
        if (form.Image is null || form.Image.Length == 0)
            return BadRequest(new[] { new { field = nameof(form.Image), error = "Image file is required." } });

        await using var input = form.Image.OpenReadStream();
        using var ms = new MemoryStream();
        await input.CopyToAsync(ms, cancellationToken);
        var sourceBytes = ms.ToArray();

        byte[] tiffBytes;
        try
        {
            tiffBytes = _checkImageToTiffConverter.ConvertToWfedTiff(sourceBytes);
        }
        catch (Exception ex)
        {
            return BadRequest(new[] { new { field = nameof(form.Image), error = $"Could not decode or convert image: {ex.Message}" } });
        }

        var isRear = string.Equals(form.Side?.Trim(), "rear", StringComparison.OrdinalIgnoreCase);
        var validation = isRear
            ? await _checkImageFormatValidator.ValidateRearImageAsync(tiffBytes, cancellationToken)
            : await _checkImageFormatValidator.ValidateFrontImageAsync(tiffBytes, cancellationToken);

        if (!validation.IsSuccess)
            return HandleResult(validation);

        var downloadName = isRear ? "check-rear-wfed.tif" : "check-front-wfed.tif";
        return File(tiffBytes, "image/tiff", downloadName);
    }

    private static string ResolveClientIp(HttpContext? context)
    {
        if (context is null)
            return "0.0.0.0";

        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwarded))
        {
            var first = forwarded.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault();
            if (!string.IsNullOrEmpty(first))
                return first.Length <= 50 ? first : first[..50];
        }

        var remote = context.Connection.RemoteIpAddress;
        if (remote is null)
            return "0.0.0.0";

        if (remote.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 && remote.IsIPv4MappedToIPv6)
            remote = remote.MapToIPv4();

        return remote.ToString();
    }
}
