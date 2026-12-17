using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;

namespace StudyAbroad.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class RequirementsController : Controller
{
    private readonly ApplicationDbContext _db;

    public RequirementsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(int? universityId, int? programId)
    {
        var q = _db.Requirements
            .Include(r => r.University!).ThenInclude(u => u.Country)
            .Include(r => r.Program)
            .AsQueryable();
        if (universityId.HasValue) q = q.Where(r => r.UniversityId == universityId);
        if (programId.HasValue) q = q.Where(r => r.ProgramId == programId);

        ViewBag.UniversityId = universityId;
        ViewBag.ProgramId = programId;
        ViewBag.Universities = new SelectList(await _db.Universities.OrderBy(u => u.Name).ToListAsync(), "Id", "Name", universityId);
        ViewBag.Programs = new SelectList(await _db.Programs.OrderBy(p => p.Name).ToListAsync(), "Id", "Name", programId);
        return View(await q.OrderBy(r => r.University!.Name).ThenBy(r => r.Program!.Name).ToListAsync());
    }

    public async Task<IActionResult> Create()
    {
        await LoadLists();
        return View(new Requirement { Intake = "Fall 2027", DurationYears = 2, MinCgpa = 2.5, MinIelts = 6.0, MinToefl = 60 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Requirement model)
    {
        ModelState.Remove(nameof(Requirement.University));
        ModelState.Remove(nameof(Requirement.Program));
        ModelState.Remove(nameof(Requirement.Shortlists));
        ModelState.Remove(nameof(Requirement.Applications));
        if (!ModelState.IsValid) { await LoadLists(model.UniversityId, model.ProgramId); return View(model); }

        var dupe = await _db.Requirements.AnyAsync(r => r.UniversityId == model.UniversityId && r.ProgramId == model.ProgramId && r.Intake == model.Intake);
        if (dupe)
        {
            ModelState.AddModelError(nameof(model.Intake), "This university already has this program for the same intake. Edit the existing requirement instead.");
            await LoadLists(model.UniversityId, model.ProgramId);
            return View(model);
        }
        _db.Requirements.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Requirement added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var req = await _db.Requirements.FindAsync(id);
        if (req == null) return NotFound();
        await LoadLists(req.UniversityId, req.ProgramId);
        return View(req);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Requirement model)
    {
        ModelState.Remove(nameof(Requirement.University));
        ModelState.Remove(nameof(Requirement.Program));
        ModelState.Remove(nameof(Requirement.Shortlists));
        ModelState.Remove(nameof(Requirement.Applications));
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid) { await LoadLists(model.UniversityId, model.ProgramId); return View(model); }

        var req = await _db.Requirements.FirstOrDefaultAsync(r => r.Id == id);
        if (req == null) return NotFound();
        req.UniversityId = model.UniversityId;
        req.ProgramId = model.ProgramId;
        req.Intake = model.Intake.Trim();
        req.ApplicationDeadline = model.ApplicationDeadline;
        req.TuitionPerYearUsd = model.TuitionPerYearUsd;
        req.MinCgpa = model.MinCgpa;
        req.MinIelts = model.MinIelts;
        req.MinToefl = model.MinToefl;
        req.DurationYears = model.DurationYears;
        req.ScholarshipAvailable = model.ScholarshipAvailable;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Requirement updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var req = await _db.Requirements
            .Include(r => r.University!).ThenInclude(u => u.Country)
            .Include(r => r.Program)
            .Include(r => r.Applications)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (req == null) return NotFound();
        return View(req);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var req = await _db.Requirements.Include(r => r.Applications).Include(r => r.Shortlists).FirstOrDefaultAsync(r => r.Id == id);
        if (req == null) return NotFound();
        if (req.Applications.Any())
        {
            TempData["Error"] = "Cannot delete: students are tracking applications for this requirement.";
            return RedirectToAction(nameof(Delete), new { id });
        }
        _db.Requirements.Remove(req); // shortlists cascade
        await _db.SaveChangesAsync();
        TempData["Success"] = "Requirement deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadLists(int? uni = null, int? program = null)
    {
        ViewBag.Universities = new SelectList(await _db.Universities.Include(u => u.Country).OrderBy(u => u.Country!.Name).ThenBy(u => u.Name).ToListAsync(), "Id", "Name", uni);
        ViewBag.Programs = new SelectList(await _db.Programs.OrderBy(p => p.Name).ToListAsync(), "Id", "Name", program);
    }
}
