using StudyAbroad.Models;
using StudyAbroad.Models.ViewModels;

namespace StudyAbroad.Services;

public interface IEligibilityService
{
    EligibilityReport Evaluate(StudentProfile profile, Requirement requirement);
    List<EligibilityReport> EvaluateAll(StudentProfile profile, IEnumerable<Requirement> requirements);
}

/// <summary>
/// Rule-based eligibility checker.
/// Compares CGPA, English test score and tuition budget against stored requirements.
/// Within a small tolerance band the result is "Borderline"; outside it, "Not Eligible".
/// </summary>
public class EligibilityService : IEligibilityService
{
    private const double CgpaFailBand = 0.30;      // below min by <= 0.30 => borderline
    private const double IeltsFailBand = 0.5;      // below min by <= 0.5 band => borderline
    private const double ToeflFailBand = 10;       // below min by <= 10 iBT => borderline
    private const decimal BudgetFailBand = 0.15m;  // budget >= 85% of tuition => borderline

    public EligibilityReport Evaluate(StudentProfile profile, Requirement requirement)
    {
        var gaps = new List<EligibilityGap>();

        // ---- CGPA ---------------------------------------------------------
        if (profile.Cgpa >= requirement.MinCgpa)
        {
            // OK — no gap
        }
        else if (profile.Cgpa >= requirement.MinCgpa - CgpaFailBand)
        {
            gaps.Add(new EligibilityGap
            {
                Aspect = "CGPA",
                Required = requirement.MinCgpa.ToString("0.00"),
                Yours = profile.Cgpa.ToString("0.00"),
                Gap = $"{(requirement.MinCgpa - profile.Cgpa):0.00} below the requirement",
                IsFail = false
            });
        }
        else
        {
            gaps.Add(new EligibilityGap
            {
                Aspect = "CGPA",
                Required = requirement.MinCgpa.ToString("0.00"),
                Yours = profile.Cgpa.ToString("0.00"),
                Gap = $"{(requirement.MinCgpa - profile.Cgpa):0.00} below the requirement",
                IsFail = true
            });
        }

        // ---- English test -------------------------------------------------
        var test = (profile.LanguageTest ?? "IELTS").Trim().ToUpperInvariant();
        var score = profile.LanguageScore ?? 0;

        if (test == "TOEFL")
        {
            if (score >= requirement.MinToefl)
            {
                // OK
            }
            else if (score >= requirement.MinToefl - ToeflFailBand)
            {
                gaps.Add(new EligibilityGap
                {
                    Aspect = "TOEFL iBT",
                    Required = requirement.MinToefl.ToString(),
                    Yours = score.ToString("0"),
                    Gap = $"{requirement.MinToefl - score:0} points below the requirement",
                    IsFail = false
                });
            }
            else
            {
                gaps.Add(new EligibilityGap
                {
                    Aspect = "TOEFL iBT",
                    Required = requirement.MinToefl.ToString(),
                    Yours = score.ToString("0"),
                    Gap = $"{requirement.MinToefl - score:0} points below the requirement",
                    IsFail = true
                });
            }
        }
        else // IELTS
        {
            if (score >= requirement.MinIelts)
            {
                // OK
            }
            else if (score >= requirement.MinIelts - IeltsFailBand)
            {
                gaps.Add(new EligibilityGap
                {
                    Aspect = "IELTS",
                    Required = requirement.MinIelts.ToString("0.0"),
                    Yours = score.ToString("0.0"),
                    Gap = $"{(requirement.MinIelts - score):0.0} band(s) below the requirement",
                    IsFail = false
                });
            }
            else
            {
                gaps.Add(new EligibilityGap
                {
                    Aspect = "IELTS",
                    Required = requirement.MinIelts.ToString("0.0"),
                    Yours = score.ToString("0.0"),
                    Gap = $"{(requirement.MinIelts - score):0.0} band(s) below the requirement",
                    IsFail = true
                });
            }
        }

        // ---- Budget (tuition) ---------------------------------------------
        var tuition = requirement.TuitionPerYearUsd;
        if (tuition <= 0 || profile.AnnualBudgetUsd >= tuition)
        {
            // OK (tuition-free programs pass automatically)
        }
        else if (profile.AnnualBudgetUsd >= tuition * (1m - BudgetFailBand))
        {
            gaps.Add(new EligibilityGap
            {
                Aspect = "Budget",
                Required = $"${tuition:N0}/yr tuition",
                Yours = $"${profile.AnnualBudgetUsd:N0}/yr",
                Gap = $"${tuition - profile.AnnualBudgetUsd:N0}/yr short",
                IsFail = false
            });
        }
        else
        {
            gaps.Add(new EligibilityGap
            {
                Aspect = "Budget",
                Required = $"${tuition:N0}/yr tuition",
                Yours = $"${profile.AnnualBudgetUsd:N0}/yr",
                Gap = $"${tuition - profile.AnnualBudgetUsd:N0}/yr short",
                IsFail = true
            });
        }

        // ---- Verdict -------------------------------------------------------
        EligibilityStatus status;
        if (gaps.Any(g => g.IsFail)) status = EligibilityStatus.NotEligible;
        else if (gaps.Count > 0) status = EligibilityStatus.Borderline;
        else status = EligibilityStatus.Eligible;

        return new EligibilityReport
        {
            Requirement = requirement,
            Status = status,
            Gaps = gaps
        };
    }

    public List<EligibilityReport> EvaluateAll(StudentProfile profile, IEnumerable<Requirement> requirements)
        => requirements.Select(r => Evaluate(profile, r)).ToList();
}
