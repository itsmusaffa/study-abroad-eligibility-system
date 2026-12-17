using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;

namespace StudyAbroad.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class UniversitiesController : Controller
{
    private readonly ApplicationDbContext _db;

    public UniversitiesController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? search, int? countryId)
    {
        var q = _db.Universities.Include(u => u.Country).Include(u => u.Requirements).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(u => u.Name.Contains(s) || u.City.Contains(s));
        }
        if (countryId.HasValue) q = q.Where(u => u.CountryId == countryId);
        ViewBag.Search = search;
        ViewBag.CountryId = countryId;
        ViewBag.Countries = new SelectList(await _db.Countries.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", countryId);
        return View(await q.OrderBy(u => u.Name).ToListAsync());
    }

    public async Task<IActionResult> Create()
    {
        await LoadCountries();
        return View(new University());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(University model)
    {
        ModelState.Remove(nameof(University.Country));
        ModelState.Remove(nameof(University.Requirements));
        if (!ModelState.IsValid) { await LoadCountries(model.CountryId); return View(model); }
        _db.Universities.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"University “{model.Name}” added. Now add its programs/requirements.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var uni = await _db.Universities.FindAsync(id);
        if (uni == null) return NotFound();
        await LoadCountries(uni.CountryId);
        return View(uni);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, University model)
    {
        ModelState.Remove(nameof(University.Country));
        ModelState.Remove(nameof(University.Requirements));
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid) { await LoadCountries(model.CountryId); return View(model); }

        var uni = await _db.Universities.FirstOrDefaultAsync(u => u.Id == id);
        if (uni == null) return NotFound();
        uni.Name = model.Name.Trim();
        uni.CountryId = model.CountryId;
        uni.City = model.City.Trim();
        uni.WorldRanking = model.WorldRanking;
        uni.Website = model.Website?.Trim();
        uni.Description = model.Description?.Trim();

        await _db.SaveChangesAsync();
        TempData["Success"] = $"University “{uni.Name}” updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var uni = await _db.Universities.Include(u => u.Country).Include(u => u.Requirements).FirstOrDefaultAsync(u => u.Id == id);
        if (uni == null) return NotFound();
        return View(uni);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var uni = await _db.Universities
            .Include(u => u.Requirements).ThenInclude(r => r.Applications)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (uni == null) return NotFound();
        if (uni.Requirements.Any(r => r.Applications.Any()))
        {
            TempData["Error"] = "Cannot delete: students are tracking applications for this university's requirements. Remove those trackers or keep the university.";
            return RedirectToAction(nameof(Delete), new { id });
        }
        _db.Universities.Remove(uni); // requirements + their shortlists cascade
        await _db.SaveChangesAsync();
        TempData["Success"] = $"University “{uni.Name}” (and its requirements) deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCountries(int? selected = null)
        => ViewBag.Countries = new SelectList(await _db.Countries.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", selected);
}
