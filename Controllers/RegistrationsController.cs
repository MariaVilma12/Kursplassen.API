using System.Security.Claims;
using Kursplassen.API.DTOs;
using Kursplassen.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursplassen.API.Controllers;

[ApiController]
[Route("api/registrations")]
[Authorize(Roles = "Participant")]
public sealed class RegistrationsController(IRegistrationService registrationService) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<RegistrationResponse>>> GetMine(CancellationToken cancellationToken) =>
        Ok(await registrationService.GetMineAsync(CurrentUserId(), cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await registrationService.CancelAsync(CurrentUserId(), id, cancellationToken);
        return NoContent();
    }

    private Guid CurrentUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id)
            ? id
            : throw new ApiException(401, "Invalid token", "The authenticated user identifier is invalid.");
}
