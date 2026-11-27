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
    /// <summary>Lists registrations belonging to the authenticated participant, with course titles.</summary>
    /// <remarks>The participant identity is taken from the JWT. Registration responses contain course information without exposing other participants.</remarks>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">The participant's registrations.</response>
    /// <response code="401">A valid bearer token is required.</response>
    /// <response code="403">The authenticated account is not a Participant.</response>
    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<RegistrationResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<RegistrationResponse>>> GetMine(CancellationToken cancellationToken) =>
        Ok(await registrationService.GetMineAsync(CurrentUserId(), cancellationToken));

    /// <summary>Cancels a registration owned by the authenticated participant, freeing its course place.</summary>
    /// <remarks>A participant can cancel only their own registration. Repeating the cancellation returns 409 Conflict.</remarks>
    /// <param name="id">Registration identifier in UUID format.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="204">The registration was cancelled.</response>
    /// <response code="401">A valid bearer token is required.</response>
    /// <response code="403">The authenticated account is not a Participant.</response>
    /// <response code="404">The registration does not exist or belongs to another participant.</response>
    /// <response code="409">The registration has already been cancelled.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status409Conflict)]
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
