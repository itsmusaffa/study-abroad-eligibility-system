using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;
using StudyAbroad.Services;

namespace StudyAbroad.Controllers;

[Authorize]
public class CvMatchController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly CvMatchService _matcher;
    private readonly IWebHostEnvironment _env;

    public CvMatchController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        CvMatchService matcher,
        IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _matcher = matcher;
        _env = env;
    }

    // ---------- Upload ----------
    [HttpGet]
    public async Task<IActionResult> Upload()
    {
        var userId = _userManager.GetUserId(User)!;
        var existing = await _db.CvUploads
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.UploadedAt)
            .Take(3)
            .ToListAsync();

        ViewBag.Countries = await _db.Countries.OrderBy(c => c.Name).Select(c => c.Name).ToListAsync();
        ViewBag.ExistingCvs = existing;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(CvUploadViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Countries = await _db.Countries.OrderBy(c => c.Name).Select(c => c.Name).ToListAsync();
            ViewBag.ExistingCvs = await _db.CvUploads
                .Where(c => c.UserId == _userManager.GetUserId(User)!)
                .OrderByDescending(c => c.UploadedAt)
                .Take(3)
                .ToListAsync();
            return View(vm);
        }

        var userId = _userManager.GetUserId(User)!;

        // Save the uploaded file to wwwroot/uploads/cvs/
        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "cvs");
        Directory.CreateDirectory(uploadsDir);

        var safeFileName = $"{userId}_{DateTime.UtcNow:yyyyMMddHHmmss}_{Path.GetFileName(vm.CvFile!.FileName)}";
        var storedPath = Path.Combine(uploadsDir, safeFileName);

        using (var stream = new FileStream(storedPath, FileMode.Create))
        {
            await vm.CvFile.CopyToAsync(stream);
        }

        // Store relative path for the app (not absolute)
        var relativePath = $"/uploads/cvs/{safeFileName}";

        var record = new CvUpload
        {
            UserId = userId,
            OriginalFileName = vm.CvFile.FileName,
            StoredFilePath = relativePath,
            FieldOfStudy = vm.FieldOfStudy.Trim(),
            ExperienceLevel = vm.ExperienceLevel,
            TargetCountry = vm.TargetCountry.Trim(),
            AnnualBudgetUsd = vm.AnnualBudgetUsd,
            UploadedAt = DateTime.UtcNow
        };

        _db.CvUploads.Add(record);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"CV \"{vm.CvFile.FileName}\" uploaded successfully.";
        return RedirectToAction("Results", new { id = record.Id });
    }

    // ---------- Results ----------
    [HttpGet]
    public async Task<IActionResult> Results(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var cv = await _db.CvUploads
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (cv == null) return NotFound();

        var matches = _matcher.Match(cv);

        ViewBag.Cv = cv;
        return View(matches);
    }

    // ---------- Delete (reset) ----------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var cv = await _db.CvUploads
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (cv == null) return NotFound();

        // Try to delete the physical file (ignore if missing)
        try
        {
            var fullPath = Path.Combine(_env.WebRootPath, cv.StoredFilePath.TrimStart('/'));
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }
        catch { /* best effort */ }

        _db.CvUploads.Remove(cv);
        await _db.SaveChangesAsync();

        TempData["Success"] = "CV removed.";
        return RedirectToAction("Upload");
    }
}

public class CvUploadViewModel
{
    [Required]
    [Display(Name = "Upload your CV (PDF)")]
    public IFormFile? CvFile { get; set; }

    [Required, StringLength(120)]
    [Display(Name = "Field of study")]
    public string FieldOfStudy { get; set; } = ""; // e.g. CSE, EEE, BBA

    [Required]
    [Display(Name = "Experience level")]
    public string ExperienceLevel { get; set; } = "Fresher";

    [Required, StringLength(60)]
    [Display(Name = "Target country")]
    public string TargetCountry { get; set; } = "";

    [Range(0, 1_000_000, ErrorMessage = "Budget must be between 0 and 1,000,000 USD.")]
    [Display(Name = "Yearly budget (USD, tuition only)")]
    public decimal AnnualBudgetUsd { get; set; }
}
