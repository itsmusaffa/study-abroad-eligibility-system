using System.ComponentModel.DataAnnotations;

namespace StudyAbroad.Models.ViewModels;

public class MentorRegisterViewModel
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 6)]
    [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{6,100}$",
        ErrorMessage = "Password must contain uppercase, lowercase, number, and special character.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 6), DataType(DataType.Password)]
    [Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = "";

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

    [Range(0, 10000)]
    public decimal HourlyRate { get; set; }
}

public class MentorLoginViewModel
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 6), DataType(DataType.Password)]
    [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{6,100}$",
        ErrorMessage = "Password must contain uppercase, lowercase, number, and special character.")]
    public string Password { get; set; } = "";
}

public class MentorBookViewModel
{
    [StringLength(500)]
    public string? Message { get; set; }
}

public class MentorRateViewModel
{
    [Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(1000)]
    public string? Comment { get; set; }
}
