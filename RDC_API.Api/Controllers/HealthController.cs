using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RDC_API.Application.Health;

namespace RDC_API.Api.Controllers;

/// <summary>
/// Exposes operational health for load balancers and monitoring.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/[controller]")]
public sealed class HealthController : ControllerBase
{
    private readonly IHealthService _healthService;

    public HealthController(IHealthService healthService)
    {
        _healthService = healthService;
    }

    /// <summary>
    /// Returns application health after verifying dependencies through the service and repository layers.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(HealthStatusDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<HealthStatusDto>> GetAsync(CancellationToken cancellationToken)
    {
        var status = await _healthService.GetStatusAsync(cancellationToken);
        return Ok(status);
    }
}
