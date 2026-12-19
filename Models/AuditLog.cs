using System.ComponentModel.DataAnnotations;

namespace StudyAbroad.Models;

public class AuditLog
{
    public int Id { get; set; }

    public DateTime TimestampUtc { get; set; }

    [Required, MaxLength(80)]
    public string EventType { get; set; } = "";

    [Required, MaxLength(20)]
    public string Outcome { get; set; } = "";

    [MaxLength(450)]
    public string? ActorUserId { get; set; }

    [MaxLength(256)]
    public string? ActorName { get; set; }

    [MaxLength(64)]
    public string? IpAddress { get; set; }

    [MaxLength(80)]
    public string? EntityType { get; set; }

    [MaxLength(80)]
    public string? EntityId { get; set; }

    [MaxLength(64)]
    public string? CorrelationId { get; set; }

    [MaxLength(2000)]
    public string? Details { get; set; }
}
