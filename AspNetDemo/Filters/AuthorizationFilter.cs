
// ============================================================
// Filters/AuthorizationFilter.cs (Custom Authorization Filter)
//
// WHY: Sometimes you want to check authorization with access
// to more context than a simple policy provides — like checking
// if the user owns the resource they're trying to edit.
//
// This replaces [Authorize(Roles = "Admin")] annotations.
// Instead, you configure routes in a central location.
// ============================================================

namespace AspNetDemo.Filters;

using Microsoft.AspNetCore.Mvc.Filters;

/// <summary>
/// Custom attribute to mark which role is required.
/// But we don't check it IN the controller — the RequireRoleFilter does.
/// This is an alternative approach to AuthorizationPolicy.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequireRoleAttribute : Attribute
{
    public string[] Roles { get; }
    public RequireRoleAttribute(params string[] roles) => Roles = roles;
}

/// <summary>
/// Resource-level authorization filter.
/// Checks if the current user owns a resource before allowing
/// update/delete operations.
/// </summary>
public class ResourceOwnerFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;

        // Admin can access any resource
        if (user.IsInRole("Admin"))
        {
            await next();
            return;
        }

        // For non-admins, check if they own the resource
        // The 'userId' route param must match the logged-in user's ID
        if (context.ActionArguments.TryGetValue("userId", out var routeUserId))
        {
            var currentUserId = user.FindFirst("sub")?.Value
                             ?? user.FindFirst("userId")?.Value;

            if (currentUserId != routeUserId?.ToString())
            {
                context.Result = new Microsoft.AspNetCore.Mvc.ObjectResult(
                    AspNetDemo.Models.ApiResponse<object>.Forbidden(
                        "You can only access your own resources."))
                {
                    StatusCode = 403
                };
                return;
            }
        }

        await next();
    }
}