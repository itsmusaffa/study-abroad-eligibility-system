using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StudyAbroad.Models;

public class Mentor
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = "";

    [Required]
    public string PasswordHash { get; set; } = "";

    [Phone, StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(200)]
    public string? WhatsApp { get; set; }

    [StringLength(200)]
    public string? Messenger { get; set; }

    [StringLength(500)]
    public string? Bio { get; set; }

    [StringLength(200)]
    public string? Expertise { get; set; }

    [StringLength(200)]
    public string? Country { get; set; }

    [StringLength(200)]
    public string? City { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal HourlyRate { get; set; } = 0;

    public bool IsAvailable { get; set; } = true;

    public bool EmailConfirmed { get; set; } = false;

    public string? OtpCode { get; set; }

    public DateTime? OtpExpiry { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<MentorBooking>? Bookings { get; set; }
    public ICollection<MentorRating>? Ratings { get; set; }
    public ICollection<MentorMessage>? Messages { get; set; }
}

public class MentorBooking
{
    public int Id { get; set; }
    public int MentorId { get; set; }
    public Mentor Mentor { get; set; } = default!;

    [Required, StringLength(200)]
    public string StudentEmail { get; set; } = "";

    [Required, StringLength(100)]
    public string StudentName { get; set; } = "";

    [StringLength(500)]
    public string? Message { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum BookingStatus { Pending, Accepted, Rejected, Completed }

public class MentorRating
{
    public int Id { get; set; }
    public int MentorId { get; set; }
    public Mentor Mentor { get; set; } = default!;

    [Required, StringLength(200)]
    public string StudentEmail { get; set; } = "";

    [Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(1000)]
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class MentorMessage
{
    public int Id { get; set; }
    public int MentorId { get; set; }
    public Mentor Mentor { get; set; } = default!;

    [Required, StringLength(200)]
    public string SenderEmail { get; set; } = "";

    [Required, StringLength(100)]
    public string SenderName { get; set; } = "";

    [Required]
    public string MessageText { get; set; } = "";

    public bool IsFromMentor { get; set; }

    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public bool IsRead { get; set; } = false;
}
