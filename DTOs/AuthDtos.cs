using System.ComponentModel.DataAnnotations;

namespace Kursplassen.API.DTOs;

public sealed record RegisterRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(120, MinimumLength = 1)] string DisplayName,
    [Required, StringLength(10, MinimumLength = 5)] string Password);

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required] string Password);

public sealed record UserResponse(Guid Id, string Email, string DisplayName, string Role, DateTime CreatedAtUtc);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, UserResponse User);
