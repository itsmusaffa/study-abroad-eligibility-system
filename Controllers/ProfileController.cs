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
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuditLogService _audit;

    public ProfileController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IAuditLogService audit)
    {
        _db = db;
        _userManager = userManager;
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("Admin")) return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

        var userId = _userManager.GetUserId(User)!;
        var profile = await _db.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

        ViewBag.Programs = await _db.Programs.OrderBy(p => p.Name).Select(p => p.Name).ToListAsync();
        ViewBag.Intakes = await _db.Requirements.Select(r => r.Intake).Distinct().OrderBy(i => i).ToListAsync();

        var vm = profile == null
            ? new ProfileViewModel { FullName = (await _userManager.GetUserAsync(User))?.FullName ?? "", HomeCountry = "Bangladesh", LanguageTest = "IELTS" }
            : new ProfileViewModel
            {
                FullName = profile.FullName,
                LastDegree = profile.LastDegree,
                Cgpa = profile.Cgpa,
                LanguageTest = profile.LanguageTest,
                LanguageScore = profile.LanguageScore,
                AnnualBudgetUsd = profile.AnnualBudgetUsd,
                PreferredProgram = profile.PreferredProgram,
                PreferredIntake = profile.PreferredIntake,
                HomeCountry = profile.HomeCountry
            };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ProfileViewModel vm)
    {
        ViewBag.Programs = await _db.Programs.OrderBy(p => p.Name).Select(p => p.Name).ToListAsync();
        ViewBag.Intakes = await _db.Requirements.Select(r => r.Intake).Distinct().OrderBy(i => i).ToListAsync();

        if (!ModelState.IsValid) return View(vm);

        // Cross-field sanity: IELTS vs TOEFL range
        if (vm.LanguageScore is not null)
        {
            if (vm.LanguageTest == "IELTS" && vm.LanguageScore is > 9)
                ModelState.AddModelError(nameof(vm.LanguageScore), "IELTS score must be between 0 and 9.");
            if (vm.LanguageTest == "TOEFL" && vm.LanguageScore is > 120)
                ModelState.AddModelError(nameof(vm.LanguageScore), "TOEFL iBT score must be between 0 and 120.");
            if (!ModelState.IsValid) return View(vm);
        }

        var userId = _userManager.GetUserId(User)!;
        var profile = await _db.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
        var isNewProfile = profile == null;
        if (profile == null)
        {
            profile = new StudentProfile { UserId = userId };
            _db.StudentProfiles.Add(profile);
        }

        profile.FullName = vm.FullName.Trim();
        profile.LastDegree = vm.LastDegree.Trim();
        profile.Cgpa = vm.Cgpa;
        profile.LanguageTest = vm.LanguageTest;
        profile.LanguageScore = vm.LanguageScore;
        profile.AnnualBudgetUsd = vm.AnnualBudgetUsd;
        profile.PreferredProgram = vm.PreferredProgram;
        profile.PreferredIntake = vm.PreferredIntake;
        profile.HomeCountry = string.IsNullOrWhiteSpace(vm.HomeCountry) ? "Bangladesh" : vm.HomeCountry.Trim();
        profile.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await _audit.LogAsync(
            isNewProfile ? "Profile.Created" : "Profile.Updated",
            "Success",
            entityType: "StudentProfile",
            entityId: profile.Id.ToString(),
            details: isNewProfile ? "Student profile created" : "Student profile updated",
            actorUserId: userId,
            actorName: vm.FullName.Trim());
        TempData["Success"] = "Your profile has been saved. Eligibility results are now up to date.";
        return RedirectToAction("Index", "Eligibility");
    }
}
