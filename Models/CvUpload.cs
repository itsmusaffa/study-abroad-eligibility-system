using System.ComponentModel.DataAnnotations;

namespace StudyAbroad.Models;

/// <summary>
/// A user-uploaded CV record. Stores only metadata + file path —
/// the CV file itself is written to wwwroot/uploads/cvs/ and never parsed
/// by this project (no external PDF libraries are used).
/// Matching is done from the user-supplied profile fields.
/// </summary>
public class CvUpload
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = "";

    [Required, StringLength(200)]
    public string OriginalFileName { get; set; } = "";

    [Required, StringLength(400)]
    public string StoredFilePath { get; set; } = "";

    [Required, StringLength(120)]
    public string FieldOfStudy { get; set; } = ""; // e.g. CSE, EEE, BBA

    [Required, StringLength(40)]
    public string ExperienceLevel { get; set; } = "Fresher"; // Fresher | 1-2 years | 3+ years

    [Required, StringLength(60)]
    public string TargetCountry { get; set; } = ""; // e.g. Canada, UK, Australia

    [Range(0, 1_000_000)]
    public decimal AnnualBudgetUsd { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
