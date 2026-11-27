using Kursplassen.API.DTOs;
using Kursplassen.API.Services;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace Kursplassen.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>Creates a participant account. The account role is always assigned as Participant.</summary>
    /// <remarks>Registration is public. Do not send a role or user identifier; the server assigns the Participant role.</remarks>
    /// <param name="request">Email address, display name, and password for the new participant.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="201">The participant account was created.</response>
    /// <response code="400">The request contains invalid fields.</response>
    /// <response code="409">An account with this email already exists.</response>
    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.RegisterAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    /// <summary>Authenticates a user and returns a signed JWT access token.</summary>
    /// <remarks>Send the returned token as <c>Authorization: Bearer {token}</c> when calling a protected endpoint. Login is limited to 10 attempts per minute per client IP.</remarks>
    /// <param name="request">The registered email address and password.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Authentication succeeded; the response includes token expiry and user details.</response>
    /// <response code="400">The request contains invalid fields.</response>
    /// <response code="401">The email or password is invalid.</response>
    /// <response code="429">The client exceeded the limit of 10 login attempts per minute.</response>
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken) =>
        Ok(await authService.LoginAsync(request, cancellationToken));
}
