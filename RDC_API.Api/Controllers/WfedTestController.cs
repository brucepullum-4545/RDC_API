using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RDC_API.Application.Wfed.Images;
using RDC_API.Application.Wfed.TestTransmission;

namespace RDC_API.Api.Controllers;

/// <summary>
/// Certification / lab endpoints: minimal WFED-style ICL bytes and sample TIFF conversion for Wells Fargo test cycles and layout verification.
/// Not used for live deposit processing.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/wfed/test")]
public sealed class WfedTestController : ControllerBase
{
    private readonly IWebHostEnvironment _environment;
    private readonly IWfedTestTransmissionFileGenerator _generator;
    private readonly IWfedCheckImageToTiffConverter _tiffConverter;

    public WfedTestController(
        IWebHostEnvironment environment,
        IWfedTestTransmissionFileGenerator generator,
        IWfedCheckImageToTiffConverter tiffConverter)
    {
        _environment = environment;
        _generator = generator;
        _tiffConverter = tiffConverter;
    }

    /// <summary>
    /// Converts bundled PNG samples to WFED-style TIFF (CCITT G4, 200 DPI), optionally saves <c>.tif</c> next to the PNGs,
    /// and returns a minimal Image Cash Letter file with <strong>two properties</strong> (two type 61 credits / two DDAs, small deposit method).
    /// Property A uses <c>sample-check-front/rear.png</c>; property B uses <c>sample-check-property2-front/rear.png</c>.
    /// </summary>
    /// <param name="persistConvertedTiffs">
    /// When true, writes <c>sample-check-*.tif</c> and <c>sample-check-property2-*.tif</c> under <c>TestData/Wfed</c>.
    /// </param>
    [HttpGet("sample-transmission")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSampleTransmissionAsync(
        [FromQuery] bool persistConvertedTiffs = false,
        CancellationToken cancellationToken = default)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        var baseDir = Path.Combine(_environment.ContentRootPath, "TestData", "Wfed");
        var aFrontPng = Path.Combine(baseDir, "sample-check-front.png");
        var aRearPng = Path.Combine(baseDir, "sample-check-rear.png");
        var bFrontPng = Path.Combine(baseDir, "sample-check-property2-front.png");
        var bRearPng = Path.Combine(baseDir, "sample-check-property2-rear.png");

        if (!System.IO.File.Exists(aFrontPng) || !System.IO.File.Exists(aRearPng) ||
            !System.IO.File.Exists(bFrontPng) || !System.IO.File.Exists(bRearPng))
        {
            return NotFound(new
            {
                error = "Missing TestData/Wfed PNGs. Expected sample-check-front.png, sample-check-rear.png, sample-check-property2-front.png, sample-check-property2-rear.png."
            });
        }

        static async Task<byte[]> ReadAllAsync(string path, CancellationToken ct)
        {
            await using var fs = System.IO.File.OpenRead(path);
            using var ms = new MemoryStream();
            await fs.CopyToAsync(ms, ct);
            return ms.ToArray();
        }

        var aFrontTiff = _tiffConverter.ConvertToWfedTiff(await ReadAllAsync(aFrontPng, cancellationToken));
        var aRearTiff = _tiffConverter.ConvertToWfedTiff(await ReadAllAsync(aRearPng, cancellationToken));
        var bFrontTiff = _tiffConverter.ConvertToWfedTiff(await ReadAllAsync(bFrontPng, cancellationToken));
        var bRearTiff = _tiffConverter.ConvertToWfedTiff(await ReadAllAsync(bRearPng, cancellationToken));

        if (persistConvertedTiffs)
        {
            await System.IO.File.WriteAllBytesAsync(Path.Combine(baseDir, "sample-check-front.tif"), aFrontTiff, cancellationToken);
            await System.IO.File.WriteAllBytesAsync(Path.Combine(baseDir, "sample-check-rear.tif"), aRearTiff, cancellationToken);
            await System.IO.File.WriteAllBytesAsync(Path.Combine(baseDir, "sample-check-property2-front.tif"), bFrontTiff, cancellationToken);
            await System.IO.File.WriteAllBytesAsync(Path.Combine(baseDir, "sample-check-property2-rear.tif"), bRearTiff, cancellationToken);
        }

        var businessDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var bytes = _generator.BuildSampleImageCashLetterTwoProperties(
            aFrontTiff,
            aRearTiff,
            bFrontTiff,
            bRearTiff,
            businessDate);
        const string fileName = "wfed-sample-test-two-properties.icl";
        return File(bytes, "application/octet-stream", fileName);
    }
}
