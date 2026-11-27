using Kursplassen.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kursplassen.API.Data;

public static class DevelopmentDataSeeder
{
    private static readonly Guid InstructorId = Guid.Parse("a32d9f6e-c2f1-4f4e-a7f3-37d6929db101");
    private static readonly Guid ParticipantId = Guid.Parse("a32d9f6e-c2f1-4f4e-a7f3-37d6929db102");
    private static readonly Guid PublishedCourseId = Guid.Parse("a32d9f6e-c2f1-4f4e-a7f3-37d6929db201");
    private static readonly Guid DraftCourseId = Guid.Parse("a32d9f6e-c2f1-4f4e-a7f3-37d6929db202");

    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var password = configuration["DemoData:Password"];
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 5 or > 10)
            throw new InvalidOperationException("DemoData:Password must be configured and contain 5-10 characters.");

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        var instructor = await GetOrCreateUserAsync(
            db, hasher, InstructorId, "instructor.demo@kursplassen.local", "Demo Instructor",
            UserRole.Instructor, password, cancellationToken);
        var participant = await GetOrCreateUserAsync(
            db, hasher, ParticipantId, "participant.demo@kursplassen.local", "Demo Participant",
            UserRole.Participant, password, cancellationToken);

        await AddCourseIfMissingAsync(db, new Course
        {
            Id = PublishedCourseId,
            OwnerUserId = instructor.Id,
            Title = "Demo: Introduction to C#",
            Description = "A sample published course for trying the catalogue and registration endpoints.",
            StartsAtUtc = DateTime.UtcNow.AddDays(30),
            EndsAtUtc = DateTime.UtcNow.AddDays(30).AddHours(2),
            Location = "Online",
            Capacity = 3,
            Status = CourseStatus.Published,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        }, cancellationToken);

        await AddCourseIfMissingAsync(db, new Course
        {
            Id = DraftCourseId,
            OwnerUserId = instructor.Id,
            Title = "Demo: Draft course",
            Description = "A sample unpublished course visible only to its instructor.",
            StartsAtUtc = DateTime.UtcNow.AddDays(45),
            EndsAtUtc = DateTime.UtcNow.AddDays(45).AddHours(2),
            Location = "Online",
            Capacity = 10,
            Status = CourseStatus.Draft,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        }, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(DevelopmentDataSeeder));
        logger.LogInformation(
            "Development sample data is ready: instructor {InstructorId}, participant {ParticipantId}, published course {CourseId}",
            instructor.Id, participant.Id, PublishedCourseId);
    }

    private static async Task<User> GetOrCreateUserAsync(
        AppDbContext db,
        IPasswordHasher<User> hasher,
        Guid id,
        string email,
        string displayName,
        UserRole role,
        string password,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(candidate => candidate.Email == email, cancellationToken);
        if (user is not null)
        {
            if (user.Role != role)
                throw new InvalidOperationException($"Development seed account '{email}' exists with an unexpected role.");
            return user;
        }

        user = new User
        {
            Id = id,
            Email = email,
            DisplayName = displayName,
            Role = role,
            CreatedAtUtc = DateTime.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);
        return user;
    }

    private static async Task AddCourseIfMissingAsync(
        AppDbContext db,
        Course course,
        CancellationToken cancellationToken)
    {
        if (!await db.Courses.AnyAsync(existing => existing.Id == course.Id, cancellationToken))
            db.Courses.Add(course);
    }
}
