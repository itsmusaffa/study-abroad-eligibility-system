using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;

namespace StudyAbroad.Services;

public class OtpService : IOtpService
{
    private readonly ApplicationDbContext _db;
    private readonly IEmailService _email;
    private static readonly Random _random = new();

    public OtpService(ApplicationDbContext db, IEmailService email)
    {
        _db = db;
        _email = email;
    }

    public async Task<string> GenerateOtpAsync(string email, OtpPurpose purpose)
    {
        var code = GenerateSixDigitCode();
        var expiresAt = DateTime.UtcNow.AddMinutes(10);

        // Invalidate any previous pending OTP for this email + purpose
        var pending = await _db.EmailOtps
            .Where(o => o.Email == email && o.Purpose == purpose.ToString() && !o.IsUsed && o.ExpiresAt > DateTime.UtcNow)
            .ToListAsync();
        foreach (var p in pending)
        {
            p.IsUsed = true;
        }

        var otp = new EmailOtp
        {
            Email = email,
            OtpCode = code,
            Purpose = purpose.ToString(),
            ExpiresAt = expiresAt,
            IsUsed = false,
            CreatedAt = DateTime.UtcNow
        };
        _db.EmailOtps.Add(otp);
        await _db.SaveChangesAsync();

        // Deliver OTP via local "email" service (writes to wwwroot/sent-emails for dev)
        await _email.SendOtpEmailAsync(email, code, purpose, expiresAt);

        return code;
    }

    public async Task<bool> ValidateOtpAsync(string email, string otpCode, OtpPurpose purpose)
    {
        var otp = await _db.EmailOtps
            .Where(o => o.Email == email
                     && o.OtpCode == otpCode
                     && o.Purpose == purpose.ToString()
                     && !o.IsUsed
                     && o.ExpiresAt > DateTime.UtcNow)
            .FirstOrDefaultAsync();

        if (otp == null) return false;

        otp.IsUsed = true;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> HasPendingOtpAsync(string email, OtpPurpose purpose)
    {
        return await _db.EmailOtps
            .AnyAsync(o => o.Email == email
                       && o.Purpose == purpose.ToString()
                       && !o.IsUsed
                       && o.ExpiresAt > DateTime.UtcNow);
    }

    private static string GenerateSixDigitCode()
    {
        lock (_random)
        {
            return _random.Next(100000, 999999).ToString();
        }
    }
}

public interface IEmailService
{
    Task SendOtpEmailAsync(string toEmail, string otpCode, OtpPurpose purpose, DateTime expiresAt);
}

/// <summary>
/// Development email service: writes OTP emails to wwwroot/sent-emails/ instead of
/// calling an external SMTP/API. No keys, no external dependencies.
/// </summary>
public class LocalFileEmailService : IEmailService
{
    private readonly IWebHostEnvironment _env;

    public LocalFileEmailService(IWebHostEnvironment env) => _env = env;

    public async Task SendOtpEmailAsync(string toEmail, string otpCode, OtpPurpose purpose, DateTime expiresAt)
    {
        var dir = Path.Combine(_env.WebRootPath, "sent-emails");
        Directory.CreateDirectory(dir);

        var fileName = $"{Guid.NewGuid():N}_{purpose}.html";
        var path = Path.Combine(dir, fileName);

        var subject = purpose == OtpPurpose.Register
            ? "Your StudyAbroad verification code"
            : "Your StudyAbroad password reset code";

        var html = $$"""
            <!DOCTYPE html>
            <html><head><meta charset="utf-8"><title>{{subject}}</title></head>
            <body style="font-family:Segoe UI,sans-serif;background:#f7f5f0;padding:24px;">
            <div style="max-width:600px;margin:auto;background:#fff;border:1px solid #e4dfd2;border-radius:16px;padding:32px;color:#212b36;">
              <h2 style="color:#102a43;margin-top:0">{{subject}}</h2>
              <p>Hello,</p>
              <p>Your one-time password (OTP) is:</p>
              <div style="font-size:32px;font-weight:800;letter-spacing:8px;background:#e2f3ea;border:1px dashed #177e50;border-radius:10px;padding:16px;text-align:center;color:#177e50;display:inline-block;margin:20px 0;">{{otpCode}}</div>
              <p>This code expires in 10 minutes. Do not share it with anyone.</p>
              <p style="color:#5b6b7c;font-size:13px;">If you did not request this, please ignore this email.</p>
            </div>
            </body></html>
            """;

        await File.WriteAllTextAsync(path, html);
    }
}
