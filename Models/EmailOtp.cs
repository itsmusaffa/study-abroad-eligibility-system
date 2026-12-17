using System.ComponentModel.DataAnnotations;

namespace StudyAbroad.Models;

/// <summary>
/// One-time password (OTP) for email verification and password reset.
/// Stored in SQLite; cleaned up by expiry.
/// </summary>
public class EmailOtp
{
    public int Id { get; set; }

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, StringLength(6)]
    public string OtpCode { get; set; } = "";

    [Required]
    public string Purpose { get; set; } = ""; // "Register" | "ForgotPassword"

    public DateTime ExpiresAt { get; set; }

    public bool IsUsed { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
