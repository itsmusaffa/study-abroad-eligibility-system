using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace StudyAbroad.Services;

public class AuditAdminChangeFilter : IAsyncActionFilter
{
    private readonly IAuditLogService _audit;

    public AuditAdminChangeFilter(IAuditLogService audit) => _audit = audit;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();

        var isAdminPost = context.HttpContext.Request.Method == HttpMethods.Post
                          && context.RouteData.Values["area"]?.ToString() == "Admin";
        var isRedirect = executed.Result is RedirectResult
                         or RedirectToActionResult
                         or RedirectToRouteResult
                         or LocalRedirectResult;

        if (!isAdminPost || !isRedirect || !context.ModelState.IsValid || executed.Exception is not null)
            return;

        var controller = context.RouteData.Values["controller"]?.ToString() ?? "Unknown";
        var action = context.RouteData.Values["action"]?.ToString() ?? "Unknown";
        var entityId = context.RouteData.Values["id"]?.ToString();

        if (string.IsNullOrWhiteSpace(entityId)
            && context.HttpContext.Request.HasFormContentType)
        {
            entityId = context.HttpContext.Request.Form["id"].FirstOrDefault();
        }

        await _audit.LogAsync(
            "Admin.Change",
            "Success",
            entityType: $"Admin/{controller}",
            entityId: entityId,
            details: $"Action={action}");
    }
}
