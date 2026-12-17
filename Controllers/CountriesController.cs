using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;

namespace StudyAbroad.Controllers;

public class CountriesController : Controller
{
    private readonly ApplicationDbContext _db;

    public CountriesController(ApplicationDbContext db) => _db = db;

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var countries = await _db.Countries
            .Include(c => c.Documents)
            .Include(c => c.Universities)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(countries);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var country = await _db.Countries
            .Include(c => c.Documents)
            .Include(c => c.Universities)!.ThenInclude(u => u.Requirements)!.ThenInclude(r => r.Program)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (country == null) return NotFound();
        return View(country);
    }
}
