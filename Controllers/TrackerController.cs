using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;
using StudyAbroad.Services;

namespace StudyAbroad.Controllers;

[Authorize]
public class TrackerController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuditLogService _audit;

    public TrackerController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IAuditLogService audit)
    {
        _db = db;
        _userManager = userManager;
        _audit = audit;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;
        var apps = await _db.Applications
            .Include(a => a.Requirement!).ThenInclude(r => r.University!).ThenInclude(u => u.Country)
            .Include(a => a.Requirement!).ThenInclude(r => r.Program)
            .Include(a => a.Documents)
            .Where(a => a.UserId == userId)
            .ToListAsync();

        apps = apps
            .OrderBy(a => a.EffectiveDeadline ?? DateTime.MaxValue)
            .ToList();

        ViewBag.Overdue = apps.Where(a => a.EffectiveDeadline.HasValue && a.EffectiveDeadline.Value.Date < DateTime.Today).ToList();
        ViewBag.DueSoon = apps.Where(a => a.EffectiveDeadline.HasValue
            && a.EffectiveDeadline.Value.Date >= DateTime.Today
            && a.EffectiveDeadline.Value.Date <= DateTime.Today.AddDays(30)).ToList();
        return View(apps);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int requirementId)
    {
        var userId = _userManager.GetUserId(User)!;
        var requirement = await _db.Requirements
            .Include(r => r.University!).ThenInclude(u => u.Country!).ThenInclude(c => c.Documents)
            .FirstOrDefaultAsync(r => r.Id == requirementId);
        if (requirement == null) return NotFound();

        var existing = await _db.Applications.FirstOrDefaultAsync(a => a.UserId == userId && a.RequirementId == requirementId);
        if (existing != null)
        {
            TempData["Info"] = "You are already tracking this application.";
            return RedirectToAction(nameof(Details), new { id = existing.Id });
        }

        var app = new ApplicationTracker
        {
            UserId = userId,
            RequirementId = requirementId,
            Status = ApplicationStatus.Planning
        };
        foreach (var docName in DocumentCatalog.BuildChecklist(requirement.University!.Country!))
        {
            app.Documents.Add(new TrackerDocument { Name = docName });
        }

        _db.Applications.Add(app);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(
            "Application.Added",
            "Success",
            entityType: "ApplicationTracker",
            entityId: app.Id.ToString(),
            details: $"Requirement={requirementId}");
        TempData["Success"] = "Application added to your tracker. Work through the checklist!";
        return RedirectToAction(nameof(Details), new { id = app.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var app = await _db.Applications
            .Include(a => a.Requirement!).ThenInclude(r => r.University!).ThenInclude(u => u.Country!).ThenInclude(c => c.Documents)
            .Include(a => a.Requirement!).ThenInclude(r => r.Program)
            .Include(a => a.Documents)
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

        if (app == null) return NotFound();
        return View(app);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, ApplicationStatus status, string? notes, DateTime? deadlineOverride)
    {
        var userId = _userManager.GetUserId(User)!;
        var app = await _db.Applications.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
        if (app == null) return NotFound();

        app.Status = status;
        app.Notes = notes;
        app.DeadlineOverride = deadlineOverride;
        await _db.SaveChangesAsync();
        await _audit.LogAsync(
            "Application.StatusUpdated",
            "Success",
            entityType: "ApplicationTracker",
            entityId: app.Id.ToString(),
            details: $"Status={status}");
        TempData["Success"] = $"Status updated to {status.Label()}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleDocument(int documentId)
    {
        var userId = _userManager.GetUserId(User)!;
        var doc = await _db.TrackerDocuments
            .Include(d => d.Application)
            .FirstOrDefaultAsync(d => d.Id == documentId && d.Application!.UserId == userId);
        if (doc == null) return NotFound();

        doc.IsDone = !doc.IsDone;
        await _db.SaveChangesAsync();
        await _audit.LogAsync(
            "Application.DocumentToggled",
            "Success",
            entityType: "TrackerDocument",
            entityId: doc.Id.ToString(),
            details: $"Done={doc.IsDone}");
        return RedirectToAction(nameof(Details), new { id = doc.ApplicationId });
    }

    [HttpGet]
    public async Task<IActionResult> AddDocument(int applicationId)
    {
        var userId = _userManager.GetUserId(User)!;
        var app = await _db.Applications
            .Include(a => a.Requirement!).ThenInclude(r => r.University!).ThenInclude(u => u.Country)
            .Include(a => a.Requirement!).ThenInclude(r => r.Program)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId);

        if (app is null) return NotFound();

        return View(app);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDocument(int applicationId, string name)
    {
        var userId = _userManager.GetUserId(User)!;
        var app = await _db.Applications.FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId);
        if (app == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(name))
        {
            var document = new TrackerDocument
            {
                ApplicationId = app.Id,
                Name = name.Trim()
            };
            _db.TrackerDocuments.Add(document);
            await _db.SaveChangesAsync();
            await _audit.LogAsync(
                "Application.DocumentAdded",
                "Success",
                entityType: "TrackerDocument",
                entityId: app.Id.ToString(),
                details: "Checklist document added");
            TempData["DocumentAdded"] = document.Name;
            TempData["DocumentAddedId"] = document.Id;
        }
        return RedirectToAction(nameof(Details), new { id = applicationId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveDocument(int documentId)
    {
        var userId = _userManager.GetUserId(User)!;
        var doc = await _db.TrackerDocuments
            .Include(d => d.Application)
            .FirstOrDefaultAsync(d => d.Id == documentId && d.Application!.UserId == userId);
        if (doc == null) return NotFound();

        var appId = doc.ApplicationId;
        _db.TrackerDocuments.Remove(doc);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(
            "Application.DocumentRemoved",
            "Success",
            entityType: "TrackerDocument",
            entityId: doc.Id.ToString(),
            details: $"Application={appId}");
        TempData["Success"] = "Document removed.";
        return RedirectToAction(nameof(Details), new { id = appId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var app = await _db.Applications.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
        if (app != null)
        {
            _db.Applications.Remove(app);
            await _db.SaveChangesAsync();
            await _audit.LogAsync(
                "Application.Removed",
                "Success",
                entityType: "ApplicationTracker",
                entityId: app.Id.ToString(),
                details: "Application removed");
            TempData["Success"] = "Application removed from your tracker.";
        }
        return RedirectToAction(nameof(Index));
    }
}
