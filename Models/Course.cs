namespace Kursplassen.API.Models;

public enum CourseStatus
{
    Draft,
    Published,
    Cancelled
}

public sealed class Course
{
    public Guid Id { get; set; }
    public Guid OwnerUserId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public string Location { get; set; } = "";
    public uint Capacity { get; set; }
    public CourseStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public User Owner { get; set; } = null!;
    public ICollection<CourseRegistration> Registrations { get; set; } = new List<CourseRegistration>();
}
