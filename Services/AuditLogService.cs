using System.Security.Claims;
using StudyAbroad.Data;
using StudyAbroad.Models;

namespace StudyAbroad.Services;

public class AuditLogService : IAuditLogService
{
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditLogService(ApplicationDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(
        string eventType,
        string outcome,
        string? entityType = null,
        string? entityId = null,
        string? details = null,
        string? actorUserId = null,
        string? actorName = null)
    {
        var context = _httpContextAccessor.HttpContext;
        var user = context?.User;

        var log = new AuditLog
        {
            TimestampUtc = DateTime.UtcNow,
            EventType = eventType.Trim(),
            Outcome = outcome.Trim(),
            ActorUserId = actorUserId ?? user?.FindFirstValue(ClaimTypes.NameIdentifier),
            ActorName = actorName ?? user?.Identity?.Name,
            IpAddress = context?.Connection.RemoteIpAddress?.ToString(),
            EntityType = entityType,
            EntityId = entityId,
            CorrelationId = context?.TraceIdentifier,
            Details = Sanitize(details)
        };

        _db.AuditLogs.Add(log);
        await _db.SaveChangesAsync();
    }

    private static string? Sanitize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var cleaned = new string(value
            .Where(ch => !char.IsControl(ch) || ch == '\n' || ch == '\r' || ch == '\t')
            .ToArray());

        return cleaned.Length <= 2000 ? cleaned : cleaned[..2000];
    }
}
