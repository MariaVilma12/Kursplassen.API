using Kursplassen.API.Data;
using Kursplassen.API.DTOs;
using Kursplassen.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Kursplassen.API.Services;

public interface ICourseService
{
    Task<IReadOnlyList<CourseResponse>> GetPublishedAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<CourseResponse>> GetOwnedAsync(Guid ownerId, CancellationToken cancellationToken);
    Task<CourseResponse> GetOwnedByIdAsync(Guid ownerId, Guid id, CancellationToken cancellationToken);
    Task<CourseResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<CourseResponse> CreateAsync(Guid ownerId, CourseRequest request, CancellationToken cancellationToken);
    Task<CourseResponse> UpdateAsync(Guid ownerId, Guid id, CourseRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid ownerId, Guid id, CancellationToken cancellationToken);
}

public sealed class CourseService(AppDbContext db) : ICourseService
{
    public async Task<IReadOnlyList<CourseResponse>> GetPublishedAsync(CancellationToken cancellationToken) =>
        await Map(db.Courses.Where(course =>
                course.Status == CourseStatus.Published && course.StartsAtUtc > DateTime.UtcNow))
            .OrderBy(course => course.StartsAtUtc).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CourseResponse>> GetOwnedAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await Map(db.Courses.Where(course => course.OwnerUserId == ownerId))
            .OrderByDescending(course => course.UpdatedAtUtc).ToListAsync(cancellationToken);

    public async Task<CourseResponse> GetOwnedByIdAsync(Guid ownerId, Guid id, CancellationToken cancellationToken) =>
        await Map(db.Courses.Where(course => course.Id == id && course.OwnerUserId == ownerId))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new ApiException(404, "Course not found", "The course was not found.");

    public async Task<CourseResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var course = await Map(db.Courses.Where(course => course.Id == id && course.Status == CourseStatus.Published))
            .SingleOrDefaultAsync(cancellationToken);
        return course ?? throw new ApiException(404, "Course not found", "The published course was not found.");
    }

    public async Task<CourseResponse> CreateAsync(Guid ownerId, CourseRequest request, CancellationToken cancellationToken)
    {
        ValidateContent(request);
        ValidateDates(request);
        var now = DateTime.UtcNow;
        var course = new Course
        {
            Id = Guid.NewGuid(), OwnerUserId = ownerId, Title = request.Title.Trim(),
            Description = request.Description.Trim(), StartsAtUtc = request.StartsAtUtc,
            EndsAtUtc = request.EndsAtUtc, Location = request.Location.Trim(),
            Capacity = request.Capacity, Status = Enum.Parse<CourseStatus>(request.Status, true),
            CreatedAtUtc = now, UpdatedAtUtc = now
        };
        db.Courses.Add(course);
        await db.SaveChangesAsync(cancellationToken);
        return await GetOwnedCourseAsync(ownerId, course.Id, cancellationToken);
    }

    public async Task<CourseResponse> UpdateAsync(Guid ownerId, Guid id, CourseRequest request, CancellationToken cancellationToken)
    {
        ValidateContent(request);
        ValidateDates(request);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var course = await db.Courses
            .FromSqlInterpolated($"SELECT * FROM courses WHERE id = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (course is null || course.OwnerUserId != ownerId)
            throw new ApiException(404, "Course not found", "The course was not found.");
        if (request.Capacity < await db.Registrations.CountAsync(
                registration => registration.CourseId == id && registration.ActiveParticipantUserId != null, cancellationToken))
        {
            throw new ApiException(409, "Capacity too low", "Capacity cannot be lower than the number of active registrations.");
        }

        course.Title = request.Title.Trim();
        course.Description = request.Description.Trim();
        course.StartsAtUtc = request.StartsAtUtc;
        course.EndsAtUtc = request.EndsAtUtc;
        course.Location = request.Location.Trim();
        course.Capacity = request.Capacity;
        course.Status = Enum.Parse<CourseStatus>(request.Status, true);
        course.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetOwnedCourseAsync(ownerId, id, cancellationToken);
    }

    public async Task DeleteAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var course = await db.Courses
            .FromSqlInterpolated($"SELECT * FROM courses WHERE id = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (course is null || course.OwnerUserId != ownerId)
            throw new ApiException(404, "Course not found", "The course was not found.");
        var registrations = await db.Registrations
            .Where(registration => registration.CourseId == id)
            .ToListAsync(cancellationToken);
        if (registrations.Any(registration => registration.ActiveParticipantUserId != null))
            throw new ApiException(409, "Course has active registrations",
                "A course cannot be deleted while it has active registrations.");

        db.Registrations.RemoveRange(registrations);
        db.Courses.Remove(course);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<CourseResponse> GetOwnedCourseAsync(Guid ownerId, Guid id, CancellationToken cancellationToken) =>
        await Map(db.Courses.Where(course => course.Id == id && course.OwnerUserId == ownerId))
            .SingleAsync(cancellationToken);

    private static IQueryable<CourseResponse> Map(IQueryable<Course> query) =>
        query.Select(course => new CourseResponse(
            course.Id, course.Title, course.Description, course.StartsAtUtc,
            course.EndsAtUtc, course.Location, course.Capacity,
            course.Status == CourseStatus.Draft ? "draft" :
                course.Status == CourseStatus.Published ? "published" : "cancelled",
            course.Registrations.LongCount(registration => registration.ActiveParticipantUserId != null),
            (long)course.Capacity - course.Registrations.LongCount(registration => registration.ActiveParticipantUserId != null),
            course.CreatedAtUtc, course.UpdatedAtUtc));

    private static void ValidateDates(CourseRequest request)
    {
        if (request.StartsAtUtc.Kind != DateTimeKind.Utc || request.EndsAtUtc.Kind != DateTimeKind.Utc)
            throw new ApiException(400, "Invalid course dates", "Start and end timestamps must use UTC (Z).");
        if (request.EndsAtUtc <= request.StartsAtUtc)
            throw new ApiException(400, "Invalid course dates", "End time must be after start time.");
    }

    private static void ValidateContent(CourseRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ApiException(400, "Invalid course", "Title cannot be empty.");
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new ApiException(400, "Invalid course", "Description cannot be empty.");
        if (string.IsNullOrWhiteSpace(request.Location))
            throw new ApiException(400, "Invalid course", "Location cannot be empty.");
    }
}
