using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;

namespace StudyAbroad.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<HomeController> _logger;

    public HomeController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, ILogger<HomeController> logger)
    {
        _db = db;
        _userManager = userManager;
        _logger = logger;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        ViewBag.CountryCount = await _db.Countries.CountAsync();
        ViewBag.UniversityCount = await _db.Universities.CountAsync();
        ViewBag.ProgramCount = await _db.Programs.CountAsync();
        ViewBag.RequirementCount = await _db.Requirements.CountAsync();
        ViewBag.FeaturedCountries = await _db.Countries.OrderBy(c => c.Name).Take(8).ToListAsync();

        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = _userManager.GetUserId(User)!;
            ViewBag.HasProfile = await _db.StudentProfiles.AnyAsync(p => p.UserId == userId);
            ViewBag.UpcomingDeadlines = await _db.Applications
                .Include(a => a.Requirement!).ThenInclude(r => r.University!).ThenInclude(u => u.Country)
                .Include(a => a.Requirement!).ThenInclude(r => r.Program)
                .Where(a => a.UserId == userId)
                .OrderBy(a => a.DeadlineOverride ?? a.Requirement!.ApplicationDeadline ?? DateTime.MaxValue)
                .Take(3)
                .ToListAsync();
        }
        return View();
    }

    [AllowAnonymous]
    public IActionResult Privacy() => View();

    [AllowAnonymous]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
