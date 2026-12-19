using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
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

public class LocalFileEmailService : IEmailService
{
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public LocalFileEmailService(IWebHostEnvironment env, IConfiguration config)
    {
        _env = env;
        _config = config;
    }

    public async Task SendOtpEmailAsync(string toEmail, string otpCode, OtpPurpose purpose, DateTime expiresAt)
    {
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

        // ব্যাকআপ হিসেবে লোকাল ফোল্ডারেও সেভ থাকবে
        var dir = Path.Combine(_env.ContentRootPath, "App_Data", "sent-emails");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"{Guid.NewGuid():N}_{purpose}.html");
        await File.WriteAllTextAsync(path, html);

        // আসল Gmail ইনবক্সে পাঠানোর কোড
        var senderEmail = _config["GmailSettings:Email"];
        var appPassword = _config["GmailSettings:AppPassword"];

        if (!string.IsNullOrWhiteSpace(senderEmail) && !string.IsNullOrWhiteSpace(appPassword))
        {
            using var client = new SmtpClient("smtp" + ".gmail.com", 587)
            {
                Credentials = new NetworkCredential(senderEmail, appPassword),
                EnableSsl = true
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, "StudyAbroad System"),
                Subject = subject,
                Body = html,
                IsBodyHtml = true
            };
            mailMessage.To.Add(toEmail);

            await client.SendMailAsync(mailMessage);
        }
    }
}
