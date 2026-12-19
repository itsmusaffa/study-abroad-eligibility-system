using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using StudyAbroad.Models;
using StudyAbroad.Models.ViewModels;
using StudyAbroad.Services;

namespace StudyAbroad.Controllers;

[EnableRateLimiting("controller-ip")]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IOtpService _otp;
    private readonly RateLimitService _rateLimit;
    private readonly ILogger<AccountController> _logger;

    public AccountController(UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IOtpService otp,
        RateLimitService rateLimit,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _otp = otp;
        _rateLimit = rateLimit;
        _logger = logger;
    }

    // ---------- Login ----------
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        // Rate limit: max 5 attempts per IP per minute
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_rateLimit.IsAllowed($"login:{ip}", 5, 60))
        {
            SetAudit("Login.Failed", "Failure", details: "IP rate limit exceeded");
            ModelState.AddModelError(string.Empty, "Too many login attempts. Please try again after 1 minute.");
            return View(model);
        }

        if (!ModelState.IsValid)
        {
            SetAudit("Login.Failed", "Failure", details: "Invalid input");
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user == null)
        {
            SetAudit("Login.Failed", "Failure", details: "Unknown account");
            ModelState.AddModelError(string.Empty, "Invalid login attempt. Please check your email and password.");
            return View(model);
        }

        // Require email confirmation before allowing login
        if (!user.EmailConfirmed)
        {
            SetAudit("Login.Failed", "Failure", user.Id, "Email address is unconfirmed");
            ModelState.AddModelError(string.Empty, "Please verify your email address before logging in. Check your inbox (or the sent-emails folder) for the verification code.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            SetAudit("Login.Success", "Success", user.Id, "Password login");
            _logger.LogInformation("User {Email} logged in.", user.Email);
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            if (await _userManager.IsInRoleAsync(user, "Admin"))
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            SetAudit("Login.LockedOut", "Failure", user.Id, "Account locked after repeated failed attempts");
            ModelState.AddModelError(string.Empty, "This account is temporarily locked. Please try again after 15 minutes.");
            return View(model);
        }

        SetAudit("Login.Failed", "Failure", user.Id, "Invalid credentials");
        ModelState.AddModelError(string.Empty, "Invalid login attempt. Please check your email and password.");
        return View(model);
    }

    // ---------- Register (step 1: create account, send OTP) ----------
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        // Rate limit: max 3 registrations per IP per minute
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_rateLimit.IsAllowed($"register:{ip}", 3, 60))
        {
            SetAudit("Register.Failed", "Failure", details: "IP rate limit exceeded");
            ModelState.AddModelError(string.Empty, "Too many registration attempts. Please try again after 1 minute.");
            return View(model);
        }

        if (!ModelState.IsValid)
        {
            SetAudit("Register.Failed", "Failure", details: "Invalid input");
            return View(model);
        }

        var existing = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (existing != null)
        {
            SetAudit("Register.Failed", "Failure", details: "Email already exists");
            ModelState.AddModelError(string.Empty, "An account with this email already exists.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            FullName = model.FullName.Trim(),
            EmailConfirmed = false // must verify OTP first
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            SetAudit("Register.Failed", "Failure", details: "Identity creation failed");
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Student");
        SetAudit("Register.Success", "Success", user.Id, "Student account created");

        // Generate and send OTP for email verification
        await _otp.GenerateOtpAsync(user.Email!, OtpPurpose.Register);

        TempData["Info"] = "Account created. A verification code has been sent to your email. Please enter it below to activate your account.";
        return RedirectToAction("VerifyOtp", new { email = user.Email, purpose = "Register" });
    }

    private void SetAudit(
        string action,
        string outcome,
        string? actorUserId = null,
        string? details = null)
    {
        HttpContext.Items["AuditAction"] = action;
        HttpContext.Items["AuditOutcome"] = outcome;
        HttpContext.Items["AuditActorUserId"] = actorUserId;
        HttpContext.Items["AuditEntityType"] = "User";
        HttpContext.Items["AuditDetails"] = details;
    }

    // ---------- Verify OTP ----------
    [HttpGet]
    [AllowAnonymous]
    public IActionResult VerifyOtp(string email, string purpose = "Register", string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(email))
            return RedirectToAction("Login");

        ViewData["ReturnUrl"] = returnUrl;
        return View(new VerifyOtpViewModel { Email = email, Purpose = purpose, ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var purpose = Enum.TryParse<OtpPurpose>(model.Purpose, out var p) ? p : OtpPurpose.Register;

        var isValid = await _otp.ValidateOtpAsync(model.Email, model.OtpCode, purpose);
        if (!isValid)
        {
            ModelState.AddModelError(string.Empty, "Invalid or expired verification code. Please request a new one.");
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "User account not found.");
            return View(model);
        }

        if (purpose == OtpPurpose.Register)
        {
            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);
            await _signInManager.SignInAsync(user, isPersistent: false);
            _logger.LogInformation("User {Email} registered and verified.", user.Email);
            TempData["Success"] = $"Welcome aboard, {user.FullName}! Your account is verified. Please complete your academic profile.";
            var returnUrl = model.ReturnUrl;
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Profile");
        }
        else // ForgotPassword
        {
            TempData["Success"] = "Verification successful. Please enter your new password.";
            return RedirectToAction("ResetPassword", new { email = model.Email, otp = model.OtpCode });
        }
    }

    // ---------- Resend OTP ----------
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendOtp(string email, string purpose = "Register")
    {
        if (string.IsNullOrWhiteSpace(email))
            return BadRequest();

        await _otp.GenerateOtpAsync(email.Trim(), Enum.TryParse<OtpPurpose>(purpose, out var p) ? p : OtpPurpose.Register);
        TempData["Info"] = "A new verification code has been sent to your email.";
        return RedirectToAction("VerifyOtp", new { email, purpose });
    }

    // ---------- Forgot Password ----------
    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        // Rate limit: max 3 requests per IP per minute
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_rateLimit.IsAllowed($"forgot:{ip}", 3, 60))
        {
            ModelState.AddModelError(string.Empty, "Too many reset requests. Please try again after 1 minute.");
            return View(model);
        }

        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user == null)
        {
            // Don't reveal whether the email exists
            ViewData["Info"] = "If an account exists with this email, a password reset code has been sent.";
            return View(model);
        }

        await _otp.GenerateOtpAsync(user.Email!, OtpPurpose.ForgotPassword);

        TempData["Info"] = "A password reset code has been sent to your email. Please enter it below.";
        return RedirectToAction("VerifyOtp", new { email = user.Email, purpose = "ForgotPassword" });
    }

    // ---------- Reset Password ----------
    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string email, string otp)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(otp))
            return RedirectToAction("ForgotPassword");

        ViewData["Email"] = email;
        ViewData["Otp"] = otp;
        return View(new ResetPasswordViewModel { Email = email, OtpCode = otp });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        // Rate limit: max 5 reset attempts per IP per minute
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!_rateLimit.IsAllowed($"reset:{ip}", 5, 60))
        {
            ModelState.AddModelError(string.Empty, "Too many reset attempts. Please try again after 1 minute.");
            return View(model);
        }

        if (!ModelState.IsValid) return View(model);

        // Validate OTP first
        var otpValid = await _otp.ValidateOtpAsync(model.Email, model.OtpCode, OtpPurpose.ForgotPassword);
        if (!otpValid)
        {
            ModelState.AddModelError(string.Empty, "Invalid or expired verification code.");
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "User account not found.");
            return View(model);
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
        if (result.Succeeded)
        {
            _logger.LogInformation("Password reset for user {Email}.", user.Email);
            TempData["Success"] = "Your password has been reset successfully. You can now log in.";
            return RedirectToAction("Login");
        }

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
        return View(model);
    }

    // ---------- Logout ----------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
