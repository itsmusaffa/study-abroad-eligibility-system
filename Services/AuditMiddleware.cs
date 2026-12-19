namespace StudyAbroad.Services;

public class AuditMiddleware
{
    private readonly RequestDelegate _next;

    public AuditMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IAuditLogService audit)
    {
        await _next(context);

        if (!context.Items.TryGetValue("AuditAction", out var actionValue)
            || actionValue is not string action)
        {
            return;
        }

        var outcome = context.Items.TryGetValue("AuditOutcome", out var outcomeValue)
            && outcomeValue is string outcomeText
                ? outcomeText
                : "Success";
        var actorUserId = context.Items.TryGetValue("AuditActorUserId", out var actorValue)
            && actorValue is string actorText
                ? actorText
                : null;
        var entityType = context.Items.TryGetValue("AuditEntityType", out var entityTypeValue)
            && entityTypeValue is string entityTypeText
                ? entityTypeText
                : null;
        var entityId = context.Items.TryGetValue("AuditEntityId", out var entityIdValue)
            && entityIdValue is string entityIdText
                ? entityIdText
                : null;
        var details = context.Items.TryGetValue("AuditDetails", out var detailsValue)
            && detailsValue is string detailsText
                ? detailsText
                : null;

        await audit.LogAsync(
            action,
            outcome,
            entityType,
            entityId,
            details,
            actorUserId);
    }
}
