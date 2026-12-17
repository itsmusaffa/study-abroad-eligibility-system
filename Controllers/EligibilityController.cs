using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;
using StudyAbroad.Models.ViewModels;
using StudyAbroad.Services;

namespace StudyAbroad.Controllers;

[Authorize]
public class EligibilityController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEligibilityService _eligibility;

    public EligibilityController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IEligibilityService eligibility)
    {
        _db = db;
        _userManager = userManager;
        _eligibility = eligibility;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? country, string? status, string? search)
    {
        var userId = _userManager.GetUserId(User)!;
        var profile = await _db.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

        var vm = new EligibilityPageViewModel { Profile = profile!, CountryFilter = country, StatusFilter = status, Search = search };
        if (profile == null) return View(vm);

        var requirements = await _db.Requirements
            .Include(r => r.University!).ThenInclude(u => u.Country)
            .Include(r => r.Program)
            .ToListAsync();

        var reports = _eligibility.EvaluateAll(profile, requirements);

        if (!string.IsNullOrWhiteSpace(country))
            reports = reports.Where(r => r.Requirement.University?.Country?.Name == country).ToList();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<EligibilityStatus>(status, out var st))
            reports = reports.Where(r => r.Status == st).ToList();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            reports = reports.Where(r =>
                (r.Requirement.University?.Name.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (r.Requirement.Program?.Name.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        vm.Reports = reports
            .OrderBy(r => r.Status == EligibilityStatus.Eligible ? 0 : r.Status == EligibilityStatus.Borderline ? 1 : 2)
            .ThenBy(r => r.Requirement.University?.WorldRanking ?? int.MaxValue)
            .ToList();

        ViewBag.Countries = await _db.Countries.OrderBy(c => c.Name).Select(c => c.Name).ToListAsync();
        return View(vm);
    }
}
