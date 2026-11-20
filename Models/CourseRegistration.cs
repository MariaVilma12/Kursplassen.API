namespace Kursplassen.API.Models;

public sealed class CourseRegistration
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid ParticipantsUserId { get; set; }
    public DateTime RegisteredAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public Guid? ActiveParticipantUserId { get; set; }
    public Course Course { get; set; } = null!;
    public User Participant { get; set; } = null!;
    public User? ActiveParticipant { get; set; }
}
