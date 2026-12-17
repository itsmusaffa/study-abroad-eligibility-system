using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;

namespace StudyAbroad.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ProgramsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ProgramsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? search)
    {
        var q = _db.Programs.Include(p => p.Requirements).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(p => p.Name.Contains(s) || p.DegreeLevel.Contains(s));
        }
        ViewBag.Search = search;
        return View(await q.OrderBy(p => p.Name).ToListAsync());
    }

    public IActionResult Create() => View(new StudyProgram());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudyProgram model)
    {
        ModelState.Remove(nameof(StudyProgram.Requirements));
        if (!ModelState.IsValid) return View(model);
        if (await _db.Programs.AnyAsync(p => p.Name == model.Name))
        {
            ModelState.AddModelError(nameof(model.Name), "A program with this name already exists.");
            return View(model);
        }
        _db.Programs.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Program “{model.Name}” added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var program = await _db.Programs.FindAsync(id);
        if (program == null) return NotFound();
        return View(program);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StudyProgram model)
    {
        ModelState.Remove(nameof(StudyProgram.Requirements));
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid) return View(model);

        var program = await _db.Programs.FirstOrDefaultAsync(p => p.Id == id);
        if (program == null) return NotFound();
        program.Name = model.Name.Trim();
        program.DegreeLevel = model.DegreeLevel;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Program “{program.Name}” updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var program = await _db.Programs.Include(p => p.Requirements).FirstOrDefaultAsync(p => p.Id == id);
        if (program == null) return NotFound();
        return View(program);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var program = await _db.Programs.Include(p => p.Requirements).FirstOrDefaultAsync(p => p.Id == id);
        if (program == null) return NotFound();
        if (program.Requirements.Any())
        {
            TempData["Error"] = $"Cannot delete “{program.Name}”: {program.Requirements.Count} requirement(s) reference it. Delete those first.";
            return RedirectToAction(nameof(Delete), new { id });
        }
        _db.Programs.Remove(program);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Program “{program.Name}” deleted.";
        return RedirectToAction(nameof(Index));
    }
}
