using System.Data;
using Kursplassen.API.Data;
using Kursplassen.API.DTOs;
using Kursplassen.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Kursplassen.API.Services;

public interface IRegistrationService
{
    Task<RegistrationResponse> RegisterAsync(Guid participantId, Guid courseId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RegistrationResponse>> GetMineAsync(Guid participantId, CancellationToken cancellationToken);
    Task CancelAsync(Guid participantId, Guid registrationId, CancellationToken cancellationToken);
}

public sealed class RegistrationService(AppDbContext db, ILogger<RegistrationService> logger) : IRegistrationService
{
    public async Task<RegistrationResponse> RegisterAsync(Guid participantId, Guid courseId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var course = await db.Courses
            .FromSqlInterpolated($"SELECT * FROM courses WHERE id = {courseId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (course is null)
            throw new ApiException(404, "Course not found", "The published course was not found.");
        if (course.Status != CourseStatus.Published)
            throw new ApiException(409, "Course is not open", "Registrations are only available for published courses.");
        if (course.StartsAtUtc <= DateTime.UtcNow)
            throw new ApiException(409, "Course has started", "Registration is not available after the course has started.");
        if (await db.Registrations.AnyAsync(
                registration => registration.CourseId == courseId &&
                                registration.ActiveParticipantUserId == participantId, cancellationToken))
        {
            throw new ApiException(409, "Already registered", "You already have an active registration for this course.");
        }

        var activeCount = await db.Registrations.CountAsync(
            registration => registration.CourseId == courseId && registration.ActiveParticipantUserId != null, cancellationToken);
        if (activeCount >= course.Capacity)
            throw new ApiException(409, "Course is full", "No places are available for this course.");

        var registration = new CourseRegistration
        {
            Id = Guid.NewGuid(), CourseId = courseId, ParticipantsUserId = participantId,
            ActiveParticipantUserId = participantId, RegisteredAtUtc = DateTime.UtcNow
        };
        db.Registrations.Add(registration);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Participant {ParticipantId} registered for course {CourseId}", participantId, courseId);
        return new RegistrationResponse(registration.Id, registration.CourseId, registration.ParticipantsUserId,
            registration.RegisteredAtUtc, null, course.Title);
    }

    public async Task<IReadOnlyList<RegistrationResponse>> GetMineAsync(Guid participantId, CancellationToken cancellationToken) =>
        await db.Registrations
            .Where(registration => registration.ParticipantsUserId == participantId)
            .OrderByDescending(registration => registration.RegisteredAtUtc)
            .Select(registration => new RegistrationResponse(
                registration.Id, registration.CourseId, registration.ParticipantsUserId,
                registration.RegisteredAtUtc, registration.CancelledAtUtc, registration.Course.Title))
            .ToListAsync(cancellationToken);

    public async Task CancelAsync(Guid participantId, Guid registrationId, CancellationToken cancellationToken)
    {
        var registration = await db.Registrations.SingleOrDefaultAsync(
            item => item.Id == registrationId && item.ParticipantsUserId == participantId, cancellationToken)
            ?? throw new ApiException(404, "Registration not found", "The registration was not found.");
        if (registration.CancelledAtUtc is not null)
            throw new ApiException(409, "Already cancelled", "The registration has already been cancelled.");

        registration.CancelledAtUtc = DateTime.UtcNow;
        registration.ActiveParticipantUserId = null;
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Participant {ParticipantId} cancelled registration {RegistrationId}",
            participantId, registrationId);
    }
}
