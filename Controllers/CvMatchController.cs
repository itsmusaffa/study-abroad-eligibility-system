using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;
using StudyAbroad.Services;

namespace StudyAbroad.Controllers;

[Authorize]
[EnableRateLimiting("controller-ip")]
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
    [RequestSizeLimit(5 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 5 * 1024 * 1024)]
    public async Task<IActionResult> Upload(CvUploadViewModel vm)
    {
        if (vm.CvFile is not null && !await IsAllowedUploadAsync(vm.CvFile))
        {
            ModelState.AddModelError(
                nameof(vm.CvFile),
                "Upload a PDF file no larger than 5 MB.");
        }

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

        var uploadsDir = Path.Combine(_env.ContentRootPath, "App_Data", "uploads", "cvs");
        Directory.CreateDirectory(uploadsDir);

        var extension = Path.GetExtension(vm.CvFile!.FileName).ToLowerInvariant();
        var safeFileName = $"{Guid.NewGuid():N}{extension}";
        var storedPath = Path.Combine(uploadsDir, safeFileName);

        using (var stream = new FileStream(storedPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, true))
        {
            await vm.CvFile.CopyToAsync(stream);
        }

        var relativePath = Path.Combine("uploads", "cvs", safeFileName).Replace('\\', '/');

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

    [HttpGet]
    public async Task<IActionResult> Download(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var cv = await _db.CvUploads
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (cv is null) return NotFound();

        var fullPath = GetStoredCvFullPath(cv.StoredFilePath);
        if (fullPath is null || !System.IO.File.Exists(fullPath))
            return NotFound();

        var extension = Path.GetExtension(cv.StoredFilePath);
        var downloadName = $"cv-{cv.Id}{extension}";
        return PhysicalFile(fullPath, "application/pdf", downloadName, enableRangeProcessing: true);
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

        var fullPath = GetStoredCvFullPath(cv.StoredFilePath);
        if (fullPath is not null && System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }

        _db.CvUploads.Remove(cv);
        await _db.SaveChangesAsync();

        TempData["Success"] = "CV removed.";
        return RedirectToAction("Upload");
    }

    private async Task<bool> IsAllowedUploadAsync(IFormFile file)
    {
        const long maxSize = 5 * 1024 * 1024;
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowedExtensions = new[] { ".pdf" };

        if (file.Length <= 0 || file.Length > maxSize || !allowedExtensions.Contains(extension))
            return false;

        var expectedContentType = "application/pdf";

        if (!string.Equals(file.ContentType, expectedContentType, StringComparison.OrdinalIgnoreCase))
            return false;

        var signature = new byte[8];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(signature.AsMemory(0, signature.Length));

        return extension switch
        {
            ".pdf" => bytesRead >= 5
                      && signature[0] == 0x25 && signature[1] == 0x50
                      && signature[2] == 0x44 && signature[3] == 0x46
                      && signature[4] == 0x2D,
            _ => false
        };
    }

    private string? GetStoredCvFullPath(string storedFilePath)
    {
        var root = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "App_Data", "uploads", "cvs"));
        var fullPath = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "App_Data", storedFilePath));
        var relative = Path.GetRelativePath(root, fullPath);

        if (relative == ".." || relative.StartsWith($"..{Path.DirectorySeparatorChar}")
            || relative.StartsWith($"..{Path.AltDirectorySeparatorChar}")
            || Path.IsPathRooted(relative))
        {
            return null;
        }

        return fullPath;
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
