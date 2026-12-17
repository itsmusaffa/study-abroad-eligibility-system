using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;
using StudyAbroad.Models.ViewModels;
using StudyAbroad.Services;

namespace StudyAbroad.Controllers;

public class UniversitiesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEligibilityService _eligibility;

    public UniversitiesController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IEligibilityService eligibility)
    {
        _db = db;
        _userManager = userManager;
        _eligibility = eligibility;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? search, int? countryId, int? programId, decimal? maxTuition, string? sort, bool eligibleOnly = false)
    {
        var query = _db.Requirements
            .Include(r => r.University!).ThenInclude(u => u.Country)
            .Include(r => r.Program)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(r => r.University!.Name.Contains(s) || r.Program!.Name.Contains(s) || r.University.City.Contains(s));
        }
        if (countryId.HasValue) query = query.Where(r => r.University!.CountryId == countryId);
        if (programId.HasValue) query = query.Where(r => r.ProgramId == programId);
        if (maxTuition.HasValue) query = query.Where(r => r.TuitionPerYearUsd <= maxTuition);

        query = sort switch
        {
            // SQLite cannot ORDER BY decimal — cast to double (SQL Server-safe too)
            "tuition_asc" => query.OrderBy(r => (double)r.TuitionPerYearUsd),
            "tuition_desc" => query.OrderByDescending(r => (double)r.TuitionPerYearUsd),
            "ranking" => query.OrderBy(r => r.University!.WorldRanking ?? int.MaxValue),
            "deadline" => query.OrderBy(r => r.ApplicationDeadline ?? DateTime.MaxValue),
            _ => query.OrderBy(r => r.University!.Country!.Name).ThenBy(r => r.University!.Name)
        };

        var requirements = await query.ToListAsync();

        // Eligibility (only for signed-in students with a profile)
        var userId = _userManager.GetUserId(User);
        var profile = userId == null ? null : await _db.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
        var evaluations = new Dictionary<int, EligibilityReport>();
        if (profile != null)
        {
            foreach (var r in requirements) evaluations[r.Id] = _eligibility.Evaluate(profile, r);
            if (eligibleOnly)
                requirements = requirements.Where(r => evaluations[r.Id].Status != EligibilityStatus.NotEligible).ToList();
        }

        var shortlistIds = userId == null
            ? new HashSet<int>()
            : (await _db.Shortlists.Where(s => s.UserId == userId).Select(s => s.RequirementId).ToListAsync()).ToHashSet();

        ViewBag.Search = search;
        ViewBag.CountryId = countryId;
        ViewBag.ProgramId = programId;
        ViewBag.MaxTuition = maxTuition;
        ViewBag.Sort = sort;
        ViewBag.EligibleOnly = eligibleOnly && profile != null;
        ViewBag.Countries = await _db.Countries.OrderBy(c => c.Name).ToListAsync();
        ViewBag.Programs = await _db.Programs.OrderBy(p => p.Name).ToListAsync();
        ViewBag.Evaluations = evaluations;
        ViewBag.HasProfile = profile != null;
        ViewBag.ShortlistIds = shortlistIds;
        ViewBag.TuitionOptions = new decimal[] { 5000, 10000, 15000, 20000, 30000, 40000, 50000 };

        return View(requirements);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var requirement = await _db.Requirements
            .Include(r => r.University!).ThenInclude(u => u.Country!).ThenInclude(c => c.Documents)
            .Include(r => r.Program)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (requirement == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        StudentProfile? profile = userId == null ? null : await _db.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
        EligibilityReport? report = profile == null ? null : _eligibility.Evaluate(profile, requirement);
        bool shortlisted = userId != null && await _db.Shortlists.AnyAsync(s => s.UserId == userId && s.RequirementId == requirement.Id);
        bool tracked = userId != null && await _db.Applications.AnyAsync(a => a.UserId == userId && a.RequirementId == requirement.Id);

        ViewBag.Profile = profile;
        ViewBag.Report = report;
        ViewBag.Shortlisted = shortlisted;
        ViewBag.Tracked = tracked;

        // Other programs at the same university
        ViewBag.OtherOptions = await _db.Requirements
            .Include(r => r.Program)
            .Where(r => r.UniversityId == requirement.UniversityId && r.Id != requirement.Id)
            .ToListAsync();

        return View(requirement);
    }
}
