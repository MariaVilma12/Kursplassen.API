using Kursplassen.API.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Kursplassen.API.Controllers;

/// <summary>Provides API and dependency health status.</summary>
[ApiController]
public sealed class HealthController(HealthCheckService healthCheckService) : ControllerBase
{
    /// <summary>Checks API dependencies, including the MySQL database.</summary>
    /// <remarks>Returns an overall status and an individual status for each configured health check.</remarks>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">The API and its dependencies are healthy.</response>
    /// <response code="503">One or more dependencies are unhealthy.</response>
    [HttpGet("/health")]
    [ProducesResponseType<DTOs.HealthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<DTOs.HealthResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<HealthResponse>> Get(CancellationToken cancellationToken)
    {
        var report = await healthCheckService.CheckHealthAsync(cancellationToken);
        var response = new HealthResponse(
            report.Status.ToString(),
            report.Entries.ToDictionary(entry => entry.Key, entry => entry.Value.Status.ToString()));

        return StatusCode(
            report.Status == HealthStatus.Healthy
                ? StatusCodes.Status200OK
                : StatusCodes.Status503ServiceUnavailable,
            response);
    }
}
