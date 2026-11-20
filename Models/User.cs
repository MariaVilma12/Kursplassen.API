namespace Kursplassen.API.Models;

public enum UserRole
{
    Participant,
    Instructor
}

public sealed class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public UserRole Role { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public ICollection<Course> OwnedCourses { get; set; } = new List<Course>();
    public ICollection<CourseRegistration> Registrations { get; set; } = new List<CourseRegistration>();
}
