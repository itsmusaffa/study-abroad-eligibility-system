namespace StudyAbroad.Services;

public interface IAuditLogService
{
    Task LogAsync(
        string eventType,
        string outcome,
        string? entityType = null,
        string? entityId = null,
        string? details = null,
        string? actorUserId = null,
        string? actorName = null);
}
