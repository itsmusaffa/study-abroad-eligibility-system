using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;

namespace StudyAbroad.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Countries = await _db.Countries.CountAsync();
        ViewBag.Universities = await _db.Universities.CountAsync();
        ViewBag.Programs = await _db.Programs.CountAsync();
        ViewBag.Requirements = await _db.Requirements.CountAsync(); ViewBag.Mentors = await _db.Mentors.CountAsync();
        ViewBag.Students = (await _userManager.GetUsersInRoleAsync("Student")).Count;
        ViewBag.Shortlists = await _db.Shortlists.CountAsync();
        ViewBag.Applications = await _db.Applications.CountAsync();
        ViewBag.RecentProfiles = await _db.StudentProfiles
            .Include(p => p.User)
            .OrderByDescending(p => p.UpdatedAt)
            .Take(6)
            .ToListAsync();
        ViewBag.UpcomingDeadlines = await _db.Requirements
            .Include(r => r.University)!.ThenInclude(u => u!.Country)
            .Include(r => r.Program)
            .Where(r => r.ApplicationDeadline >= DateTime.Today)
            .OrderBy(r => r.ApplicationDeadline)
            .Take(6)
            .ToListAsync();
        return View();
    }
}

