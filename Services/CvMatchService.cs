using StudyAbroad.Data;
using StudyAbroad.Models;
using Microsoft.EntityFrameworkCore;

namespace StudyAbroad.Services;

/// <summary>
/// Matches a user's CV profile against the real catalog
/// (Programs + Requirements + Universities + Countries).
/// Only fields that genuinely exist in the project are used.
/// Nothing is invented — unavailable fields are shown as "Not listed".
/// </summary>
public class CvMatchService
{
    private readonly ApplicationDbContext _db;

    public CvMatchService(ApplicationDbContext db) => _db = db;

    public List<CvMatchResult> Match(CvUpload cv)
    {
        // Normalize inputs once
        var field = (cv.FieldOfStudy ?? "").Trim().ToLowerInvariant();
        var exp = (cv.ExperienceLevel ?? "").Trim();
        var country = (cv.TargetCountry ?? "").Trim();
        var budget = cv.AnnualBudgetUsd;

        // Load the full catalog once
        var requirements = _db.Requirements
            .Include(r => r.University!).ThenInclude(u => u!.Country)
            .Include(r => r.Program)
            .ToList();

        var results = new List<CvMatchResult>();

        foreach (var req in requirements)
        {
            var uni = req.University!;
            var prog = req.Program!;
            var ctry = uni.Country!;

            // --- Match signals (all based on real fields only) ---
            var matchScore = 0;
            var reasons = new List<string>();

            // Field of study → program name / degree level
            if (!string.IsNullOrEmpty(field))
            {
                var progName = (prog.Name ?? "").ToLowerInvariant();
                var degree = (prog.DegreeLevel ?? "").ToLowerInvariant();
                if (progName.Contains(field) || degree.Contains(field))
                {
                    matchScore += 30;
                    reasons.Add($"Program \"{prog.Name}\" matches your field \"{cv.FieldOfStudy}\".");
                }
            }

            // Experience level → degree level heuristic
            if (!string.IsNullOrEmpty(exp))
            {
                var degree = (prog.DegreeLevel ?? "").ToLowerInvariant();
                bool fits = exp switch
                {
                    "Fresher" => degree == "bachelors",
                    "1-2 years" => degree == "masters" || degree == "bachelors",
                    "3+ years" => degree == "masters" || degree == "phd",
                    _ => false
                };
                if (fits)
                {
                    matchScore += 20;
                    reasons.Add($"Degree level \"{prog.DegreeLevel}\" suits \"{exp}\" profile.");
                }
            }

            // Target country → university country
            if (!string.IsNullOrEmpty(country))
            {
                if (ctry.Name.Equals(country, StringComparison.OrdinalIgnoreCase))
                {
                    matchScore += 25;
                    reasons.Add($"University is in {ctry.Name}, your target country.");
                }
            }

            // Budget → tuition
            if (budget > 0 && req.TuitionPerYearUsd > 0)
            {
                if (budget >= req.TuitionPerYearUsd)
                {
                    matchScore += 25;
                    reasons.Add($"Your budget (${budget:N0}/yr) covers the tuition (${req.TuitionPerYearUsd:N0}/yr).");
                }
                else if (budget >= req.TuitionPerYearUsd * 0.85m)
                {
                    matchScore += 10;
                    reasons.Add($"Your budget is within 15% of the tuition (${req.TuitionPerYearUsd:N0}/yr).");
                }
            }

            // Only keep meaningful matches
            if (matchScore > 0)
            {
                results.Add(new CvMatchResult
                {
                    RequirementId = req.Id,
                    UniversityName = uni.Name,
                    CountryName = ctry.Name,
                    CountryFlag = ctry.FlagEmoji,
                    ProgramName = prog.Name ?? "Not listed",
                    DegreeLevel = prog.DegreeLevel ?? "Not listed",
                    Intake = req.Intake,
                    TuitionPerYearUsd = req.TuitionPerYearUsd,
                    MinCgpa = req.MinCgpa,
                    MinIelts = req.MinIelts,
                    MinToefl = req.MinToefl,
                    ScholarshipAvailable = req.ScholarshipAvailable,
                    MatchScore = matchScore,
                    Reasons = reasons,
                    Deadline = req.ApplicationDeadline,
                    WorldRanking = uni.WorldRanking,
                    Website = uni.Website,
                    City = uni.City,
                    WorkRights = ctry.WorkRights ?? "Not listed",
                    LivingCostPerYearUsd = ctry.LivingCostPerYearUsd,
                    VisaFeeUsd = ctry.VisaFeeUsd
                });
            }
        }

        // Best matches first
        return results
            .OrderByDescending(r => r.MatchScore)
            .ThenBy(r => r.UniversityName)
            .Take(10)
            .ToList();
    }
}

public class CvMatchResult
{
    public int RequirementId { get; set; }
    public string UniversityName { get; set; } = "";
    public string CountryName { get; set; } = "";
    public string CountryFlag { get; set; } = "";
    public string ProgramName { get; set; } = "";
    public string DegreeLevel { get; set; } = "";
    public string Intake { get; set; } = "";
    public decimal TuitionPerYearUsd { get; set; }
    public double MinCgpa { get; set; }
    public double MinIelts { get; set; }
    public int MinToefl { get; set; }
    public bool ScholarshipAvailable { get; set; }
    public int MatchScore { get; set; }
    public List<string> Reasons { get; set; } = new();
    public DateTime? Deadline { get; set; }
    public int? WorldRanking { get; set; }
    public string? Website { get; set; }
    public string City { get; set; } = "";
    public string WorkRights { get; set; } = "";
    public decimal LivingCostPerYearUsd { get; set; }
    public decimal VisaFeeUsd { get; set; }
}
