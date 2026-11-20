using Kursplassen.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Kursplassen.API.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseRegistration> Registrations => Set<CourseRegistration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasColumnName("id").HasColumnType("char(36)");
            entity.Property(user => user.PasswordHash).HasColumnName("password_hash");
            entity.Property(user => user.Email).HasMaxLength(254).IsRequired();
            entity.HasIndex(user => user.Email).IsUnique();
            entity.Property(user => user.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(user => user.DisplayName).HasColumnName("display_name");
            entity.Property(user => user.DisplayName).HasMaxLength(120).IsRequired();
            entity.Property(user => user.Role).HasConversion<string>().HasColumnType("enum('Participant','Instructor')");
            entity.Property(user => user.CreatedAtUtc).HasColumnName("created_at_utc");
            entity.Property(user => user.CreatedAtUtc).HasColumnType("datetime(6)");
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.ToTable("courses");
            entity.HasKey(course => course.Id);
            entity.Property(course => course.Id).HasColumnName("id").HasColumnType("char(36)");
            entity.Property(course => course.OwnerUserId).HasColumnName("owner_user_id");
            entity.Property(course => course.OwnerUserId).HasColumnType("char(36)");
            entity.Property(course => course.Title).HasMaxLength(180).IsRequired();
            entity.Property(course => course.Description).HasColumnType("text").IsRequired();
            entity.Property(course => course.StartsAtUtc).HasColumnName("starts_at_utc").HasColumnType("datetime(6)");
            entity.Property(course => course.EndsAtUtc).HasColumnName("ends_at_utc").HasColumnType("datetime(6)");
            entity.Property(course => course.Location).HasMaxLength(180).IsRequired();
            entity.Property(course => course.Capacity).HasColumnType("int unsigned");
            entity.Property(course => course.Status)
                .HasConversion(value => value.ToString().ToLowerInvariant(), value => Enum.Parse<CourseStatus>(value, true))
                .HasColumnType("enum('draft','published','cancelled')");
            entity.Property(course => course.CreatedAtUtc).HasColumnName("created_at_utc").HasColumnType("datetime(6)");
            entity.Property(course => course.UpdatedAtUtc).HasColumnName("updated_at_utc").HasColumnType("datetime(6)");
            entity.HasOne(course => course.Owner).WithMany(user => user.OwnedCourses)
                .HasForeignKey(course => course.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CourseRegistration>(entity =>
        {
            entity.ToTable("registrations");
            entity.HasKey(registration => registration.Id);
            entity.Property(registration => registration.Id).HasColumnName("id").HasColumnType("char(36)");
            entity.Property(registration => registration.CourseId).HasColumnName("course_id").HasColumnType("char(36)");
            entity.Property(registration => registration.ParticipantsUserId).HasColumnName("participants_user_id").HasColumnType("char(36)");
            entity.Property(registration => registration.ActiveParticipantUserId).HasColumnName("active_participant_user_id").HasColumnType("char(36)");
            entity.Property(registration => registration.RegisteredAtUtc).HasColumnName("registered_at_utc").HasColumnType("datetime(6)");
            entity.Property(registration => registration.CancelledAtUtc).HasColumnName("cancelled_at_utc").HasColumnType("datetime(6)");
            entity.HasIndex(registration => new { registration.CourseId, registration.ActiveParticipantUserId })
                .IsUnique();
            entity.HasIndex(registration => new { registration.CourseId, registration.CancelledAtUtc });
            entity.HasOne(registration => registration.Course).WithMany(course => course.Registrations)
                .HasForeignKey(registration => registration.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(registration => registration.Participant).WithMany(user => user.Registrations)
                .HasForeignKey(registration => registration.ParticipantsUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(registration => registration.ActiveParticipant).WithMany()
                .HasForeignKey(registration => registration.ActiveParticipantUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
