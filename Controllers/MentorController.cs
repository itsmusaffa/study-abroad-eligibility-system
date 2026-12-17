using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;
using StudyAbroad.Services;

namespace StudyAbroad.Controllers;

public class MentorController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IOtpService _otp;

    public MentorController(ApplicationDbContext db, IOtpService otp)
    {
        _db = db;
        _otp = otp;
    }

    // ---------- Helpers ----------
    private static string HashPassword(string password)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    private static bool VerifyPassword(string password, string hash)
        => HashPassword(password) == hash;

    private int? MentorId => HttpContext.Session.GetInt32("MentorId");

    private IActionResult RequireMentorLogin()
    {
        if (MentorId is null)
            return RedirectToAction("Login");
        return null!;
    }

    // ================= REGISTRATION =================
    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string fullName, string email, string password,
        string confirmPassword, string? phone, string? whatsapp, string? messenger,
        string? bio, string? expertise, string? country, string? city, decimal hourlyRate)
    {
        if (password != confirmPassword)
        {
            ModelState.AddModelError("", "Passwords do not match.");
            return View();
        }

        if (await _db.Mentors.AnyAsync(m => m.Email == email))
        {
            ModelState.AddModelError("", "Email already registered.");
            return View();
        }

        // Generate OTP and send email
        var otp = await _otp.GenerateOtpAsync(email, OtpPurpose.MentorRegister);

        // Temporarily store in session until OTP verified
        HttpContext.Session.SetString("PendingMentor_FullName", fullName);
        HttpContext.Session.SetString("PendingMentor_Email", email);
        HttpContext.Session.SetString("PendingMentor_PasswordHash", HashPassword(password));
        HttpContext.Session.SetString("PendingMentor_Phone", phone ?? "");
        HttpContext.Session.SetString("PendingMentor_WhatsApp", whatsapp ?? "");
        HttpContext.Session.SetString("PendingMentor_Messenger", messenger ?? "");
        HttpContext.Session.SetString("PendingMentor_Bio", bio ?? "");
        HttpContext.Session.SetString("PendingMentor_Expertise", expertise ?? "");
        HttpContext.Session.SetString("PendingMentor_Country", country ?? "");
        HttpContext.Session.SetString("PendingMentor_City", city ?? "");
        HttpContext.Session.SetDecimal("PendingMentor_HourlyRate", hourlyRate);

        TempData["Info"] = $"A 6-digit verification code has been sent to {email}. Please verify to complete registration.";
        return RedirectToAction("VerifyOtp", new { email });
    }

    [HttpGet]
    public IActionResult VerifyOtp(string email)
    {
        ViewBag.Email = email;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(string email, string otpCode)
    {
        var valid = await _otp.ValidateOtpAsync(email, otpCode, OtpPurpose.MentorRegister);
        if (!valid)
        {
            ModelState.AddModelError("", "Invalid or expired OTP code.");
            ViewBag.Email = email;
            return View();
        }

        // Create mentor from session data
        var mentor = new Mentor
        {
            FullName = HttpContext.Session.GetString("PendingMentor_FullName") ?? "",
            Email = email,
            PasswordHash = HttpContext.Session.GetString("PendingMentor_PasswordHash") ?? "",
            Phone = HttpContext.Session.GetString("PendingMentor_Phone") ?? null,
            WhatsApp = HttpContext.Session.GetString("PendingMentor_WhatsApp") ?? null,
            Messenger = HttpContext.Session.GetString("PendingMentor_Messenger") ?? null,
            Bio = HttpContext.Session.GetString("PendingMentor_Bio") ?? null,
            Expertise = HttpContext.Session.GetString("PendingMentor_Expertise") ?? null,
            Country = HttpContext.Session.GetString("PendingMentor_Country") ?? null,
            City = HttpContext.Session.GetString("PendingMentor_City") ?? null,
            HourlyRate = HttpContext.Session.GetDecimal("PendingMentor_HourlyRate"),
            IsAvailable = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.Mentors.Add(mentor);
        await _db.SaveChangesAsync();

        // Clear pending session
        HttpContext.Session.Remove("PendingMentor_FullName");
        HttpContext.Session.Remove("PendingMentor_Email");
        HttpContext.Session.Remove("PendingMentor_PasswordHash");
        HttpContext.Session.Remove("PendingMentor_Phone");
        HttpContext.Session.Remove("PendingMentor_WhatsApp");
        HttpContext.Session.Remove("PendingMentor_Messenger");
        HttpContext.Session.Remove("PendingMentor_Bio");
        HttpContext.Session.Remove("PendingMentor_Expertise");
        HttpContext.Session.Remove("PendingMentor_Country");
        HttpContext.Session.Remove("PendingMentor_City");
        HttpContext.Session.Remove("PendingMentor_HourlyRate");

        // Auto login
        HttpContext.Session.SetInt32("MentorId", mentor.Id);
        HttpContext.Session.SetString("MentorEmail", mentor.Email);
        HttpContext.Session.SetString("MentorName", mentor.FullName);

        TempData["Success"] = "Registration complete! You are logged in as a mentor.";
        return RedirectToAction("Profile");
    }

    // ================= LOGIN =================
    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password)
    {
        var mentor = await _db.Mentors.FirstOrDefaultAsync(m => m.Email == email);
        if (mentor is null || !VerifyPassword(password, mentor.PasswordHash))
        {
            ModelState.AddModelError("", "Invalid email or password.");
            return View();
        }

        if (!mentor.EmailConfirmed)
        {
            ModelState.AddModelError("", "Please verify your email first.");
            return View();
        }

        HttpContext.Session.SetInt32("MentorId", mentor.Id);
        HttpContext.Session.SetString("MentorEmail", mentor.Email);
        HttpContext.Session.SetString("MentorName", mentor.FullName);

        TempData["Success"] = "Welcome back, " + mentor.FullName + "!";
        return RedirectToAction("Profile");
    }

    [HttpGet]
    public IActionResult Logout()
    {
        HttpContext.Session.Remove("MentorId");
        HttpContext.Session.Remove("MentorEmail");
        HttpContext.Session.Remove("MentorName");
        TempData["Info"] = "Logged out.";
        return RedirectToAction("Login");
    }

    // ================= PROFILE =================
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var redirect = RequireMentorLogin();
        if (redirect is not null) return redirect;

        var mentor = await _db.Mentors.FindAsync(MentorId);
        if (mentor is null) return RedirectToAction("Login");

        var avgRating = await _db.MentorRatings
            .Where(r => r.MentorId == mentor.Id)
            .AverageAsync(r => (double?)r.Rating) ?? 0;

        var ratingCount = await _db.MentorRatings.CountAsync(r => r.MentorId == mentor.Id);
        var bookingCount = await _db.MentorBookings.CountAsync(b => b.MentorId == mentor.Id);

        ViewBag.AvgRating = Math.Round(avgRating, 1);
        ViewBag.RatingCount = ratingCount;
        ViewBag.BookingCount = bookingCount;
        return View(mentor);
    }

    [HttpGet]
    public async Task<IActionResult> EditProfile()
    {
        var redirect = RequireMentorLogin();
        if (redirect is not null) return redirect;

        var mentor = await _db.Mentors.FindAsync(MentorId);
        if (mentor is null) return RedirectToAction("Login");
        return View(mentor);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProfile(string phone, string? whatsapp, string? messenger,
        string? bio, string? expertise, string? country, string? city, decimal hourlyRate, bool isAvailable)
    {
        var redirect = RequireMentorLogin();
        if (redirect is not null) return redirect;

        var mentor = await _db.Mentors.FindAsync(MentorId);
        if (mentor is null) return RedirectToAction("Login");

        mentor.Phone = phone;
        mentor.WhatsApp = whatsapp;
        mentor.Messenger = messenger;
        mentor.Bio = bio;
        mentor.Expertise = expertise;
        mentor.Country = country;
        mentor.City = city;
        mentor.HourlyRate = hourlyRate;
        mentor.IsAvailable = isAvailable;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Profile updated.";
        return RedirectToAction("Profile");
    }

    // ================= SEARCH / LIST =================
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? country, string? expertise, decimal? maxRate)
    {
        var query = _db.Mentors.Include(m => m.Ratings).Where(m => m.IsAvailable);


        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(m => m.FullName.Contains(search) || (m.Expertise != null && m.Expertise.Contains(search)));

        if (!string.IsNullOrWhiteSpace(country))
            query = query.Where(m => m.Country == country);

        if (!string.IsNullOrWhiteSpace(expertise))
            query = query.Where(m => m.Expertise != null && m.Expertise.Contains(expertise));

        if (maxRate.HasValue)
            query = query.Where(m => m.HourlyRate <= maxRate.Value);

        var mentors = await query.OrderByDescending(m => m.CreatedAt).ToListAsync();

        // Attach average rating
        foreach (var m in mentors)
        {
            var avg = await _db.MentorRatings
                .Where(r => r.MentorId == m.Id)
                .AverageAsync(r => (double?)r.Rating) ?? 0;
            m.Expertise = m.Expertise; // keep
            ViewBag.AvgRatingCache ??= new Dictionary<int, double>();
            ((Dictionary<int, double>)ViewBag.AvgRatingCache!)[m.Id] = Math.Round(avg, 1);
        }

        ViewBag.Search = search;
        ViewBag.Country = country;
        ViewBag.Expertise = expertise;
        ViewBag.MaxRate = maxRate;
        ViewBag.Countries = await _db.Mentors.Include(m => m.Ratings).Where(m => m.IsAvailable)
     .Select(m => m.Country).Distinct().ToListAsync();
        ViewBag.Expertises = await _db.Mentors.Include(m => m.Ratings).Where(m => m.IsAvailable)
            .Select(m => m.Expertise).Distinct().ToListAsync();


        return View(mentors);
    }

    // ================= DETAILS =================
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var mentor = await _db.Mentors.Include(m => m.Ratings)
     .FirstOrDefaultAsync(m => m.Id == id);



        if (mentor is null) return NotFound();

        var avgRating = mentor.Ratings.Any()
            ? Math.Round(mentor.Ratings.Average(r => (double)r.Rating), 1)
            : 0;
        ViewBag.AvgRating = avgRating;
        ViewBag.RatingCount = mentor.Ratings.Count;

        // Check if current student already booked
        var studentEmail = HttpContext.Session.GetString("StudentEmail");
        ViewBag.AlreadyBooked = studentEmail is not null &&
            await _db.MentorBookings.AnyAsync(b => b.MentorId == id && b.StudentEmail == studentEmail);

        return View(mentor);
    }

    // ================= BOOK / APPLY =================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(int mentorId, string studentName, string studentEmail, string? message)
    {
        var mentor = await _db.Mentors.FindAsync(mentorId);
        if (mentor is null || !mentor.IsAvailable)
        {
            TempData["Error"] = "Mentor not available.";
            return RedirectToAction("Details", new { id = mentorId });
        }

        var existing = await _db.MentorBookings.AnyAsync(b =>
            b.MentorId == mentorId && b.StudentEmail == studentEmail && b.Status == BookingStatus.Pending);
        if (existing)
        {
            TempData["Error"] = "You already have a pending request with this mentor.";
            return RedirectToAction("Details", new { id = mentorId });
        }

        var booking = new MentorBooking
        {
            MentorId = mentorId,
            StudentName = studentName,
            StudentEmail = studentEmail,
            Message = message,
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _db.MentorBookings.Add(booking);
        await _db.SaveChangesAsync();

        // Store student info in session for viewing bookings later
        HttpContext.Session.SetString("StudentEmail", studentEmail);
        HttpContext.Session.SetString("StudentName", studentName);

        TempData["Success"] = "Application sent to " + mentor.FullName + "!";
        return RedirectToAction("MyBookings");
    }

    // ================= RATE =================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rate(int mentorId, int rating, string? comment)
    {
        // Students rate mentors — use StudentEmail from session if set
        var studentEmail = HttpContext.Session.GetString("StudentEmail") ?? "guest";

        var existing = await _db.MentorRatings.FirstOrDefaultAsync(r =>
            r.MentorId == mentorId && r.StudentEmail == studentEmail);

        if (existing is not null)
        {
            existing.Rating = rating;
            existing.Comment = comment;
            existing.CreatedAt = DateTime.UtcNow;
        }
        else
        {
            _db.MentorRatings.Add(new MentorRating
            {
                MentorId = mentorId,
                StudentEmail = studentEmail,
                Rating = rating,
                Comment = comment,
                CreatedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Thank you for rating!";
        return RedirectToAction("Details", new { id = mentorId });
    }

    // ================= STUDENT BOOKINGS =================
    [HttpGet]
    public async Task<IActionResult> MyBookings()
    {
        var studentEmail = HttpContext.Session.GetString("StudentEmail");
        if (string.IsNullOrEmpty(studentEmail))
        {
            TempData["Info"] = "Please login as student to view bookings.";
            return RedirectToAction("Index");
        }

        var bookings = await _db.MentorBookings
            .Include(b => b.Mentor)
            .Where(b => b.StudentEmail == studentEmail)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        return View(bookings);
    }

    // ================= MENTOR BOOKINGS =================
    [HttpGet]
    public async Task<IActionResult> MentorBookings()
    {
        var redirect = RequireMentorLogin();
        if (redirect is not null) return redirect;

        var bookings = await _db.MentorBookings
            .Where(b => b.MentorId == MentorId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        return View(bookings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptBooking(int id)
    {
        var redirect = RequireMentorLogin();
        if (redirect is not null) return redirect;

        var booking = await _db.MentorBookings.FindAsync(id);
        if (booking is null || booking.MentorId != MentorId) return NotFound();

        booking.Status = BookingStatus.Accepted;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Booking accepted.";
        return RedirectToAction("MentorBookings");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectBooking(int id)
    {
        var redirect = RequireMentorLogin();
        if (redirect is not null) return redirect;

        var booking = await _db.MentorBookings.FindAsync(id);
        if (booking is null || booking.MentorId != MentorId) return NotFound();

        booking.Status = BookingStatus.Rejected;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Booking rejected.";
        return RedirectToAction("MentorBookings");
    }

    // ================= CHAT =================
    [HttpGet]
    public async Task<IActionResult> Chat(int mentorId)
    {
        var mentor = await _db.Mentors.FindAsync(mentorId);
        if (mentor is null) return NotFound();

        ViewBag.Mentor = mentor;
        ViewBag.MentorId = mentorId;

        var senderEmail = HttpContext.Session.GetString("StudentEmail")
                          ?? HttpContext.Session.GetString("MentorEmail")
                          ?? "guest";
        var senderName = HttpContext.Session.GetString("StudentName")
                         ?? HttpContext.Session.GetString("MentorName")
                         ?? "User";
        ViewBag.SenderEmail = senderEmail;
        ViewBag.SenderName = senderName;
        ViewBag.IsMentor = MentorId is not null && MentorId == mentorId;

        // Load recent messages
        var messages = await _db.MentorMessages
            .Where(m => m.MentorId == mentorId)
            .OrderBy(m => m.SentAt)
            .Take(100)
            .ToListAsync();
        ViewBag.Messages = messages;

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendMessage(int mentorId, string senderEmail, string senderName, string messageText)
    {
        var mentor = await _db.Mentors.FindAsync(mentorId);
        if (mentor is null) return NotFound();

        var isFromMentor = MentorId is not null && MentorId == mentorId;

        var msg = new MentorMessage
        {
            MentorId = mentorId,
            SenderEmail = senderEmail,
            SenderName = senderName,
            MessageText = messageText,
            IsFromMentor = isFromMentor,
            SentAt = DateTime.UtcNow,
            IsRead = false
        };

        _db.MentorMessages.Add(msg);
        await _db.SaveChangesAsync();

        return Ok(new { success = true, id = msg.Id, sentAt = msg.SentAt.ToString("hh:mm tt") });
    }

    [HttpGet]
    public async Task<IActionResult> GetMessages(int mentorId)
    {
        var messages = await _db.MentorMessages
            .Where(m => m.MentorId == mentorId)
            .OrderBy(m => m.SentAt)
            .Take(100)
            .Select(m => new
            {
                id = m.Id,
                senderName = m.SenderName,
                senderEmail = m.SenderEmail,
                message = m.MessageText,
                isFromMentor = m.IsFromMentor,
                sentAt = m.SentAt.ToString("hh:mm tt"),
                isRead = m.IsRead
            })
            .ToListAsync();

        return Json(messages);
    }
}

// Session extension for decimal
public static class SessionExtensions
{
    public static void SetDecimal(this ISession session, string key, decimal value)
        => session.SetString(key, value.ToString());

    public static decimal GetDecimal(this ISession session, string key)
    {
        var s = session.GetString(key);
        return string.IsNullOrEmpty(s) ? 0 : decimal.Parse(s);
    }
}
