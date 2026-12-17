using System.ComponentModel.DataAnnotations;
using StudyAbroad.Services;

namespace StudyAbroad.Models.ViewModels;

public class IeltsCalculatorVm
{
    [Range(0, 40, ErrorMessage = "Listening raw score must be 0–40.")]
    [Display(Name = "Listening (raw 0–40)")]
    public int ListeningRaw { get; set; }

    [Range(0, 40, ErrorMessage = "Reading raw score must be 0–40.")]
    [Display(Name = "Reading – Academic (raw 0–40)")]
    public int ReadingRaw { get; set; }

    [Range(0, 9, ErrorMessage = "Writing band must be 0–9.")]
    [Display(Name = "Writing (band 0–9)")]
    public decimal WritingBand { get; set; }

    [Range(0, 9, ErrorMessage = "Speaking band must be 0–9.")]
    [Display(Name = "Speaking (band 0–9)")]
    public decimal SpeakingBand { get; set; }

    public IeltsResult? Result { get; set; }
}

public class ToeflCalculatorVm
{
    [Range(0, 30, ErrorMessage = "Reading must be 0–30.")]
    [Display(Name = "Reading (0–30)")]
    public int Reading { get; set; }

    [Range(0, 30, ErrorMessage = "Listening must be 0–30.")]
    [Display(Name = "Listening (0–30)")]
    public int Listening { get; set; }

    [Range(0, 30, ErrorMessage = "Speaking must be 0–30.")]
    [Display(Name = "Speaking (0–30)")]
    public int Speaking { get; set; }

    [Range(0, 30, ErrorMessage = "Writing must be 0–30.")]
    [Display(Name = "Writing (0–30)")]
    public int Writing { get; set; }

    public ToeflResult? Result { get; set; }
}

public class StudyPlanVm
{
    [Required]
    [Display(Name = "Test")]
    public string TestKind { get; set; } = "IELTS";

    [Display(Name = "Your current score")]
    public decimal CurrentScore { get; set; }

    [Display(Name = "Target score")]
    public decimal TargetScore { get; set; }

    public StudyPlan? Plan { get; set; }
}
