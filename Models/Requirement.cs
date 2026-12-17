using System.ComponentModel.DataAnnotations;

namespace StudyAbroad.Models;

/// <summary>
/// Admission requirement of one university for one program/intake.
/// This is the entity the eligibility checker compares against.
/// </summary>
public class Requirement
{
    public int Id { get; set; }

    [Required]
    public int UniversityId { get; set; }
    public University? University { get; set; }

    [Required]
    public int ProgramId { get; set; }
    public StudyProgram? Program { get; set; }

    [Required, StringLength(40)]
    public string Intake { get; set; } = "Fall 2026";

    [Display(Name = "Application deadline")]
    public DateTime? ApplicationDeadline { get; set; }

    [Display(Name = "Tuition per year (USD)")]
    [Range(0, 1_000_000)]
    public decimal TuitionPerYearUsd { get; set; }

    [Display(Name = "Minimum CGPA (out of 4.00)")]
    [Range(0, 4.0)]
    public double MinCgpa { get; set; }

    [Display(Name = "Minimum IELTS")]
    [Range(0, 9)]
    public double MinIelts { get; set; }

    [Display(Name = "Minimum TOEFL iBT")]
    public int MinToefl { get; set; }

    [Display(Name = "Duration (years)")]
    [Range(1, 6)]
    public int DurationYears { get; set; } = 2;

    [Display(Name = "Scholarship available")]
    public bool ScholarshipAvailable { get; set; }

    public ICollection<Shortlist> Shortlists { get; set; } = new List<Shortlist>();
    public ICollection<ApplicationTracker> Applications { get; set; } = new List<ApplicationTracker>();
}
