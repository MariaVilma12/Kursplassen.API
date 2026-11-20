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
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<CourseResponse>>> GetPublished(CancellationToken cancellationToken) =>
        Ok(await courseService.GetPublishedAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<CourseResponse>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await courseService.GetByIdAsync(id, cancellationToken));

    [HttpGet("mine")]
    [Authorize(Roles = "Instructor")]
    public async Task<ActionResult<IReadOnlyList<CourseResponse>>> GetMine(CancellationToken cancellationToken) =>
        Ok(await courseService.GetOwnedAsync(CurrentUserId(), cancellationToken));

    [HttpGet("mine/{id:guid}")]
    [Authorize(Roles = "Instructor")]
    public async Task<ActionResult<CourseResponse>> GetOwnedById(Guid id, CancellationToken cancellationToken) =>
        Ok(await courseService.GetOwnedByIdAsync(CurrentUserId(), id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = "Instructor")]
    [ProducesResponseType<CourseResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CourseResponse>> Create(CourseRequest request, CancellationToken cancellationToken)
    {
        var course = await courseService.CreateAsync(CurrentUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(GetOwnedById), new { id = course.Id }, course);
    }

    [HttpPost("{courseId:guid}/registrations")]
    [Authorize(Roles = "Participant")]
    [ProducesResponseType<RegistrationResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<RegistrationResponse>> Register(
        Guid courseId, CancellationToken cancellationToken)
    {
        var registration = await registrationService.RegisterAsync(CurrentUserId(), courseId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, registration);
    }

    [HttpPut("{courseId:guid}")]
    [Authorize(Roles = "Instructor")]
    public async Task<ActionResult<CourseResponse>> Update(Guid courseId, CourseRequest request, CancellationToken cancellationToken) =>
        Ok(await courseService.UpdateAsync(CurrentUserId(), courseId, request, cancellationToken));

    [HttpDelete("{courseId:guid}")]
    [Authorize(Roles = "Instructor")]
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
