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
public class ShortlistController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEligibilityService _eligibility;

    public ShortlistController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IEligibilityService eligibility)
    {
        _db = db;
        _userManager = userManager;
        _eligibility = eligibility;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;
        var items = await _db.Shortlists
            .Include(s => s.Requirement!).ThenInclude(r => r.University!).ThenInclude(u => u.Country)
            .Include(s => s.Requirement!).ThenInclude(r => r.Program)
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.AddedAt)
            .ToListAsync();

        var profile = await _db.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
        var trackedIds = (await _db.Applications.Where(a => a.UserId == userId).Select(a => a.RequirementId).ToListAsync()).ToHashSet();

        ViewBag.Profile = profile;
        ViewBag.Evaluations = profile == null
            ? new Dictionary<int, EligibilityReport>()
            : items.Where(i => i.Requirement != null).ToDictionary(i => i.Requirement!.Id, i => _eligibility.Evaluate(profile, i.Requirement!));
        ViewBag.TrackedIds = trackedIds;
        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int requirementId, string? returnUrl = null)
    {
        var userId = _userManager.GetUserId(User)!;
        if (!await _db.Requirements.AnyAsync(r => r.Id == requirementId))
            return NotFound();

        var exists = await _db.Shortlists.AnyAsync(s => s.UserId == userId && s.RequirementId == requirementId);
        if (exists)
        {
            TempData["Info"] = "This program is already in your shortlist.";
        }
        else
        {
            _db.Shortlists.Add(new Shortlist { UserId = userId, RequirementId = requirementId });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Added to your shortlist.";
        }
        return RedirectToLocal(returnUrl, "Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int requirementId, string? returnUrl = null)
    {
        var userId = _userManager.GetUserId(User)!;
        var item = await _db.Shortlists.FirstOrDefaultAsync(s => s.UserId == userId && s.RequirementId == requirementId);
        if (item != null)
        {
            _db.Shortlists.Remove(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Removed from shortlist.";
        }
        return RedirectToLocal(returnUrl, "Index");
    }

    public async Task<IActionResult> Compare(string? ids)
    {
        var userId = _userManager.GetUserId(User)!;
        var idList = (ids ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => int.TryParse(x.Trim(), out var v) ? v : 0)
            .Where(v => v > 0)
            .Distinct()
            .Take(4)
            .ToList();

        var items = await _db.Shortlists
            .Include(s => s.Requirement!).ThenInclude(r => r.University!).ThenInclude(u => u.Country)
            .Include(s => s.Requirement!).ThenInclude(r => r.Program)
            .Where(s => s.UserId == userId && idList.Contains(s.RequirementId))
            .ToListAsync();

        // Keep the user's chosen order
        items = items.OrderBy(i => idList.IndexOf(i.RequirementId)).ToList();

        var profile = await _db.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
        ViewBag.Evaluations = profile == null
            ? new Dictionary<int, EligibilityReport>()
            : items.ToDictionary(i => i.Requirement!.Id, i => _eligibility.Evaluate(profile, i.Requirement!));
        ViewBag.Profile = profile;
        return View(items);
    }

    private IActionResult RedirectToLocal(string? returnUrl, string fallbackAction)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction(fallbackAction);
    }
}
