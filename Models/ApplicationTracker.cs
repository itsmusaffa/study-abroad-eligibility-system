using System.ComponentModel.DataAnnotations;

namespace StudyAbroad.Models;

public enum ApplicationStatus
{
    Planning,
    PreparingDocuments,
    Applied,
    AwaitingDecision,
    OfferReceived,
    VisaProcessing,
    Completed
}

public class ApplicationTracker
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = "";

    [Required]
    public int RequirementId { get; set; }
    public Requirement? Requirement { get; set; }

    [Required]
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Planning;

    [Display(Name = "Deadline override")]
    public DateTime? DeadlineOverride { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<TrackerDocument> Documents { get; set; } = new List<TrackerDocument>();

    [Display(Name = "Effective deadline")]
    public DateTime? EffectiveDeadline => DeadlineOverride ?? Requirement?.ApplicationDeadline;

    public int DocsDone => Documents?.Count(d => d.IsDone) ?? 0;
    public int DocsTotal => Documents?.Count ?? 0;
    public int ProgressPercent => DocsTotal == 0 ? 0 : (int)Math.Round(DocsDone * 100.0 / DocsTotal);
}

public class TrackerDocument
{
    public int Id { get; set; }

    [Required]
    public int ApplicationId { get; set; }
    public ApplicationTracker? Application { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = "";

    public bool IsDone { get; set; }
}
