using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;

namespace StudyAbroad.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CountriesController : Controller
{
    private readonly ApplicationDbContext _db;

    public CountriesController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? search)
    {
        var q = _db.Countries.Include(c => c.Universities).Include(c => c.Documents).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(c => c.Name.Contains(s) || c.Code.Contains(s));
        }
        ViewBag.Search = search;
        return View(await q.OrderBy(c => c.Name).ToListAsync());
    }

    public IActionResult Create() => View(new Country());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Country model)
    {
        ModelState.Remove(nameof(Country.Universities));
        ModelState.Remove(nameof(Country.Documents));
        if (!ModelState.IsValid) return View(model);
        if (await _db.Countries.AnyAsync(c => c.Name == model.Name))
        {
            ModelState.AddModelError(nameof(model.Name), "A country with this name already exists.");
            return View(model);
        }
        _db.Countries.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Country “{model.Name}” added.";
        return RedirectToAction(nameof(Edit), new { id = model.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var country = await _db.Countries.Include(c => c.Documents).FirstOrDefaultAsync(c => c.Id == id);
        if (country == null) return NotFound();
        return View(country);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Country model)
    {
        ModelState.Remove(nameof(Country.Universities));
        ModelState.Remove(nameof(Country.Documents));
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            model.Documents = (await _db.Countries.Include(c => c.Documents).FirstAsync(c => c.Id == id)).Documents;
            return View(model);
        }
        var country = await _db.Countries.FirstOrDefaultAsync(c => c.Id == id);
        if (country == null) return NotFound();

        country.Name = model.Name.Trim();
        country.Code = model.Code.Trim().ToUpperInvariant();
        country.FlagEmoji = model.FlagEmoji?.Trim() ?? "";
        country.Currency = model.Currency?.Trim() ?? "USD";
        country.VisaRequirements = model.VisaRequirements ?? "";
        country.RequiredFundsUsd = model.RequiredFundsUsd;
        country.MinLanguageScore = model.MinLanguageScore;
        country.LivingCostPerYearUsd = model.LivingCostPerYearUsd;
        country.VisaFeeUsd = model.VisaFeeUsd;
        country.WorkRights = model.WorkRights;
        country.ScholarshipsNote = model.ScholarshipsNote;

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Country “{country.Name}” updated.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var country = await _db.Countries.Include(c => c.Universities).FirstOrDefaultAsync(c => c.Id == id);
        if (country == null) return NotFound();
        return View(country);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var country = await _db.Countries.Include(c => c.Universities).Include(c => c.Documents).FirstOrDefaultAsync(c => c.Id == id);
        if (country == null) return NotFound();
        if (country.Universities.Any())
        {
            TempData["Error"] = $"Cannot delete “{country.Name}”: it has {country.Universities.Count} universit(ies). Delete those first.";
            return RedirectToAction(nameof(Delete), new { id });
        }
        _db.Countries.Remove(country);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Country “{country.Name}” deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDocument(int countryId, string name, bool isRequired = true)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            _db.CountryDocuments.Add(new CountryDocument { CountryId = countryId, Name = name.Trim(), IsRequired = isRequired });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Checklist document added.";
        }
        return RedirectToAction(nameof(Edit), new { id = countryId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveDocument(int documentId)
    {
        var doc = await _db.CountryDocuments.FindAsync(documentId);
        if (doc != null)
        {
            var countryId = doc.CountryId;
            _db.CountryDocuments.Remove(doc);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Checklist document removed.";
            return RedirectToAction(nameof(Edit), new { id = countryId });
        }
        return RedirectToAction(nameof(Index));
    }
}
