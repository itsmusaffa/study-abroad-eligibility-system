namespace StudyAbroad.Models.ViewModels;

public enum EligibilityStatus
{
    Eligible,
    Borderline,
    NotEligible
}

public class EligibilityGap
{
    public string Aspect { get; set; } = "";     // e.g. "IELTS score"
    public string Required { get; set; } = "";   // e.g. "6.5"
    public string Yours { get; set; } = "";      // e.g. "5.5"
    public string Gap { get; set; } = "";        // e.g. "1.0 band short"
    public bool IsFail { get; set; }             // false = borderline warning
}

public class EligibilityReport
{
    public Requirement Requirement { get; set; } = null!;
    public EligibilityStatus Status { get; set; }
    public List<EligibilityGap> Gaps { get; set; } = new();

    public bool IsEligible => Status == EligibilityStatus.Eligible;
}

public class EligibilityPageViewModel
{
    public StudentProfile Profile { get; set; } = null!;
    public List<EligibilityReport> Reports { get; set; } = new();
    public string? CountryFilter { get; set; }
    public string? StatusFilter { get; set; }
    public string? Search { get; set; }
    public int EligibleCount => Reports.Count(r => r.Status == EligibilityStatus.Eligible);
    public int BorderlineCount => Reports.Count(r => r.Status == EligibilityStatus.Borderline);
    public int NotEligibleCount => Reports.Count(r => r.Status == EligibilityStatus.NotEligible);
}
