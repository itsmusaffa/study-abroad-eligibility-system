namespace StudyAbroad.Models.ViewModels;

public class CostEstimateViewModel
{
    public Requirement Requirement { get; set; } = null!;
    public string CountryName { get; set; } = "";
    public string FlagEmoji { get; set; } = "";

    public decimal TuitionPerYear { get; set; }
    public decimal LivingPerYear { get; set; }
    public decimal VisaFee { get; set; }
    public decimal RequiredFunds { get; set; }

    public decimal YearlyTotal => TuitionPerYear + LivingPerYear;
    public decimal FirstYearTotal => YearlyTotal + VisaFee;
    public decimal ProgramTotal => YearlyTotal * Requirement.DurationYears + VisaFee;

    public decimal? Budget { get; set; }
    public bool BudgetCoversYearly => Budget.HasValue && Budget.Value >= TuitionPerYear;
    public bool BudgetCoversTotal => Budget.HasValue && Budget.Value * Requirement.DurationYears >= ProgramTotal - VisaFee;
    public decimal BudgetShortfall => Budget.HasValue ? Math.Max(0, YearlyTotal - Budget.Value) : YearlyTotal;
}

public class CostPageViewModel
{
    public List<Requirement> Requirements { get; set; } = new();
    public int? SelectedRequirementId { get; set; }
    public CostEstimateViewModel? Estimate { get; set; }
    public StudentProfile? Profile { get; set; }
    public decimal BdtRate { get; set; } = 122;
}
