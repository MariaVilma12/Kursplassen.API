using System.ComponentModel.DataAnnotations;

namespace Kursplassen.API.DTOs;

public sealed record CourseRequest(
    [Required, StringLength(180, MinimumLength = 1)] string Title,
    [Required, StringLength(10000, MinimumLength = 1)] string Description,
    [Required] DateTime StartsAtUtc,
    [Required] DateTime EndsAtUtc,
    [Required, StringLength(180, MinimumLength = 1)] string Location,
    [Range(1, uint.MaxValue)] uint Capacity,
    [Required, RegularExpression("^(draft|published|cancelled)$")] string Status);

public sealed record CourseResponse(
    Guid Id, string Title, string Description, DateTime StartsAtUtc,
    DateTime EndsAtUtc, string Location, uint Capacity, string Status,
    long RegisteredParticipants, long AvailablePlaces,
    DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
