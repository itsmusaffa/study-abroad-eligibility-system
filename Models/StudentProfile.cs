using System.ComponentModel.DataAnnotations;

namespace StudyAbroad.Models;

public class StudentProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    [Required, StringLength(150)]
    [Display(Name = "Last degree")]
    public string LastDegree { get; set; } = "";

    [Range(0, 4.0, ErrorMessage = "CGPA must be between 0.00 and 4.00 (IUBAT scale)")]
    [Display(Name = "CGPA (out of 4.00)")]
    public double Cgpa { get; set; }

    [Required]
    [Display(Name = "Language test")]
    public string LanguageTest { get; set; } = "IELTS"; // IELTS or TOEFL

    [Display(Name = "Language test score")]
    [Range(0, 500)]
    public double? LanguageScore { get; set; }

    [Display(Name = "Yearly budget (USD, tuition only)")]
    [Range(0, 1000000)]
    public decimal AnnualBudgetUsd { get; set; }

    [Display(Name = "Preferred program")]
    public string? PreferredProgram { get; set; }

    [Display(Name = "Preferred intake")]
    public string? PreferredIntake { get; set; }

    [Display(Name = "Home country")]
    public string HomeCountry { get; set; } = "Bangladesh";

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
