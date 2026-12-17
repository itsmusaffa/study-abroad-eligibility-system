using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;
using StudyAbroad.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Security: Memory cache for rate limiting ----------
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<RateLimitService>();

// ---------- Session for Mentor auth ----------
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Lax;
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
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

builder.Services.AddControllersWithViews();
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
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// NOTE: HTTPS redirection is intentionally omitted so the app works behind HTTP proxies / LocalDB demos.
// app.UseHttpsRedirection();

// ---------- Security Headers (Clickjacking, MIME sniffing, XSS, CSP, HSTS) ----------
// Must be early in pipeline so headers apply to ALL responses
app.Use(async (context, next) =>
{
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
                "script-src 'self' https://cdnjs.cloudflare.com https://stackpath.bootstrapcdn.com; " +
                "style-src 'self' 'unsafe-inline' https://stackpath.bootstrapcdn.com; " +
                "img-src 'self' data: https:; " +
                "connect-src 'self'; " +
                "frame-ancestors 'none';");
        return Task.CompletedTask;
    });

    await next();
});

app.UseStaticFiles();
app.UseRouting();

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
