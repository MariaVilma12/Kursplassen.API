using System.Security.Claims;
using Kursplassen.API.DTOs;
using Kursplassen.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursplassen.API.Controllers;

[ApiController]
[Route("api/courses")]
public sealed class CoursesController(
    ICourseService courseService,
    IRegistrationService registrationService) : ControllerBase
{
    /// <summary>Lists published courses that have not started yet.</summary>
    /// <remarks>Draft, cancelled, and already-started courses are omitted. No authentication is required.</remarks>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">A list of future published courses, including capacity and available places.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<CourseResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CourseResponse>>> GetPublished(CancellationToken cancellationToken) =>
        Ok(await courseService.GetPublishedAsync(cancellationToken));

    /// <summary>Gets course details and the current active-registration count.</summary>
    /// <remarks>Published courses are visible publicly. An authenticated owning instructor may also read their own unpublished course.</remarks>
    /// <param name="courseId">Course identifier in UUID format.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Course details, capacity, registered participants, and available places.</response>
    /// <response code="404">The course does not exist or is not visible to this caller.</response>
    [HttpGet("{courseId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType<CourseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseResponse>> GetById(Guid courseId, CancellationToken cancellationToken)
    {
        Guid? instructorId = null;
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Instructor"))
            instructorId = CurrentUserId();
        return Ok(await courseService.GetByIdAsync(courseId, instructorId, cancellationToken));
    }

    /// <summary>Creates a course owned by the authenticated instructor.</summary>
    /// <remarks>Only an Instructor may call this operation. The owner is taken from the JWT, not from the request body. Date-time values must be UTC.</remarks>
    /// <param name="request">Course content, UTC schedule, capacity, and publication status.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="201">The course was created.</response>
    /// <response code="400">A course field is invalid.</response>
    /// <response code="401">A valid bearer token is required.</response>
    /// <response code="403">The authenticated account is not an Instructor.</response>
    [HttpPost]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType<CourseResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CourseResponse>> Create(CourseRequest request, CancellationToken cancellationToken)
    {
        var course = await courseService.CreateAsync(CurrentUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { courseId = course.Id }, course);
    }

    /// <summary>Registers the authenticated participant for a course.</summary>
    /// <remarks>Only a Participant may register. The participant identity is taken from the JWT. A course must be published, not yet started, and have an available place.</remarks>
    /// <param name="courseId">Identifier of the course to register for, in UUID format.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="201">The registration was created.</response>
    /// <response code="401">A valid bearer token is required.</response>
    /// <response code="403">The authenticated account is not a Participant.</response>
    /// <response code="404">The course does not exist.</response>
    /// <response code="409">The course is unavailable, full, already started, or the participant is already registered.</response>
    [HttpPost("{courseId:guid}/registrations")]
    [Authorize(Roles = "Participant")]
    [ProducesResponseType<RegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationResponse>> Register(
        Guid courseId, CancellationToken cancellationToken)
    {
        var registration = await registrationService.RegisterAsync(CurrentUserId(), courseId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, registration);
    }

    /// <summary>Updates a course owned by the authenticated instructor.</summary>
    /// <remarks>Only the instructor who owns the course may update it. Capacity cannot be reduced below its active-registration count.</remarks>
    /// <param name="courseId">Identifier of the course to update, in UUID format.</param>
    /// <param name="request">Replacement course content, UTC schedule, capacity, and status.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">The course was updated.</response>
    /// <response code="400">A course field is invalid.</response>
    /// <response code="401">A valid bearer token is required.</response>
    /// <response code="403">The authenticated account is not an Instructor.</response>
    /// <response code="404">The course does not exist or is not owned by this instructor.</response>
    /// <response code="409">The requested capacity is below the number of active registrations.</response>
    [HttpPut("{courseId:guid}")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType<CourseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseResponse>> Update(Guid courseId, CourseRequest request, CancellationToken cancellationToken) =>
        Ok(await courseService.UpdateAsync(CurrentUserId(), courseId, request, cancellationToken));

    /// <summary>Deletes an owned course if it has no active registrations.</summary>
    /// <remarks>Only the instructor who owns the course may delete it. Deletion is rejected while any active registrations remain.</remarks>
    /// <param name="courseId">Identifier of the course to delete, in UUID format.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="204">The course was deleted.</response>
    /// <response code="401">A valid bearer token is required.</response>
    /// <response code="403">The authenticated account is not an Instructor.</response>
    /// <response code="404">The course does not exist or is not owned by this instructor.</response>
    /// <response code="409">The course still has active registrations.</response>
    [HttpDelete("{courseId:guid}")]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid courseId, CancellationToken cancellationToken)
    {
        await courseService.DeleteAsync(CurrentUserId(), courseId, cancellationToken);
        return NoContent();
    }

    private Guid CurrentUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id)
            ? id
            : throw new ApiException(401, "Invalid token", "The authenticated user identifier is invalid.");
}
