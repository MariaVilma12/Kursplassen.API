namespace Kursplassen.API.DTOs;

public sealed record RegistrationResponse(
    Guid Id, Guid CourseId, Guid ParticipantsUserId, DateTime RegisteredAtUtc,
    DateTime? CancelledAtUtc, string CourseTitle);
