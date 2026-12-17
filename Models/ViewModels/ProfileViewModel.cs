using System.ComponentModel.DataAnnotations;

namespace StudyAbroad.Models.ViewModels;

public class ProfileViewModel
{
    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, StringLength(150)]
    [Display(Name = "Last degree")]
    public string LastDegree { get; set; } = "";

    [Range(0, 4.0, ErrorMessage = "CGPA must be between 0.00 and 4.00")]
    [Display(Name = "CGPA (out of 4.00)")]
    public double Cgpa { get; set; }

    [Required]
    [Display(Name = "Language test")]
    public string LanguageTest { get; set; } = "IELTS";

    [Display(Name = "Language test score")]
    [Range(0, 500, ErrorMessage = "IELTS must be 0–9, TOEFL must be 0–120")]
    public double? LanguageScore { get; set; }

    [Display(Name = "Yearly tuition budget (USD)")]
    [Range(0, 1000000)]
    public decimal AnnualBudgetUsd { get; set; }

    [Display(Name = "Preferred program")]
    public string? PreferredProgram { get; set; }

    [Display(Name = "Preferred intake")]
    public string? PreferredIntake { get; set; }

    [Display(Name = "Home country")]
    public string? HomeCountry { get; set; }
}
