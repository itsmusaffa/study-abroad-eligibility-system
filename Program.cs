using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Threading.RateLimiting;
using StudyAbroad.Data;
using StudyAbroad.Models;
using StudyAbroad.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Security: Memory cache for rate limiting ----------
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<RateLimitService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<AuditAdminChangeFilter>();

builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 120,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddFixedWindowLimiter("controller-ip", limiterOptions =>
    {
        limiterOptions.PermitLimit = 20;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueLimit = 0;
        limiterOptions.AutoReplenishment = true;
    });
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "text/plain";
        await context.HttpContext.Response.WriteAsync(
            "Too many requests. Please try again shortly.",
            cancellationToken);
    };
});

// ---------- Session for Mentor auth ----------
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// ---------- Database (SQL Server for Visual Studio / SQLite for zero-install demos) ----------
var provider = builder.Configuration["DatabaseProvider"] ?? "Sqlite";
if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
{
    var sqlServer = builder.Configuration.GetConnectionString("SqlServer")
        ?? throw new InvalidOperationException("ConnectionStrings:SqlServer is missing.");
    builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(sqlServer, o => o.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
}
else
{
    var sqlite = builder.Configuration.GetConnectionString("Sqlite")
        ?? "Data Source=studyabroad.db;Cache=Shared";
    builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(sqlite, o => o.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
}

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

builder.Services.AddControllersWithViews(options =>
    options.Filters.AddService<AuditAdminChangeFilter>());
builder.Services.AddScoped<IEligibilityService, EligibilityService>();
builder.Services.AddScoped<CvMatchService>();
builder.Services.AddScoped<IOtpService, OtpService>();
builder.Services.AddScoped<IEmailService, LocalFileEmailService>();

var app = builder.Build();

// ---------- Create schema + seed sample dataset ----------
await DbSeeder.SeedAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            var logger = context.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("GlobalExceptionHandler");
            logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.Redirect("/Home/Error");
        });
    });
    app.UseHsts();
    app.UseHttpsRedirection();
}

// NOTE: HTTPS redirection is intentionally omitted so the app works behind HTTP proxies / LocalDB demos.
// app.UseHttpsRedirection();

// ---------- Security Headers (Clickjacking, MIME sniffing, XSS, CSP, HSTS) ----------
// Must be early in pipeline so headers apply to ALL responses
app.Use(async (context, next) =>
{
    var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
    context.Items["CspNonce"] = nonce;

    context.Response.OnStarting(() =>
    {
        if (!context.Response.Headers.ContainsKey("X-Frame-Options"))
            context.Response.Headers.Append("X-Frame-Options", "DENY");
        if (!context.Response.Headers.ContainsKey("X-Content-Type-Options"))
            context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        if (!context.Response.Headers.ContainsKey("Referrer-Policy"))
            context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
        if (!context.Response.Headers.ContainsKey("X-XSS-Protection"))
            context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
        if (!context.Response.Headers.ContainsKey("Strict-Transport-Security"))
            context.Response.Headers.Append("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
        if (!context.Response.Headers.ContainsKey("Content-Security-Policy"))
            context.Response.Headers.Append("Content-Security-Policy",
                "default-src 'self'; " +
                $"script-src 'self' 'nonce-{nonce}' https://cdnjs.cloudflare.com https://stackpath.bootstrapcdn.com; " +
                "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com https://stackpath.bootstrapcdn.com; " +
                "font-src 'self' https://fonts.gstatic.com data:; " +
                "img-src 'self' data: https:; " +
                "media-src 'self' https://cdn.coverr.co https://videos.pexels.com blob:; " +
                "connect-src 'self'; " +
                "frame-ancestors 'none';");
        return Task.CompletedTask;
    });

    await next();
});

app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? "";
    var extension = Path.GetExtension(path).ToLowerInvariant();
    var isSensitivePath = path.StartsWith("/appsettings", StringComparison.OrdinalIgnoreCase)
                          || path.Equals("/studyabroad.db", StringComparison.OrdinalIgnoreCase)
                          || path.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
                          || path.StartsWith("/sent-emails/", StringComparison.OrdinalIgnoreCase)
                          || path.Equals("/.env", StringComparison.OrdinalIgnoreCase)
                          || path.StartsWith("/.git", StringComparison.OrdinalIgnoreCase);
    var isSensitiveExtension = extension is ".db" or ".db-shm" or ".db-wal" or ".env"
        or ".json" or ".bak";

    if (isSensitivePath || isSensitiveExtension)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsync("Not found.");
        return;
    }

    await next();
});

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseMiddleware<AuditMiddleware>();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "area",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
