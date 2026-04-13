
// ============================================================
// Middleware/GlobalExceptionMiddleware.cs
//
// WHY THIS IS CRITICAL:
// Without this, unhandled exceptions return an HTML error page
// (or a raw stack trace in dev mode). Angular cannot parse HTML
// as your ApiResponse format, so the app breaks in weird ways.
//
// With this middleware, ALL exceptions are caught here,
// logged, and returned as a proper ApiResponse<object> JSON.
// Angular always gets your standard format — even on crashes.
// ============================================================

namespace AspNetDemo.Middleware;

using System.Text.Json;
using AspNetDemo.Models;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IWebHostEnvironment _env;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IWebHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            // Try to execute everything downstream
            await _next(context);
        }
        catch (Exception ex)
        {
            // Something blew up — handle it gracefully
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        _logger.LogError(ex, "Unhandled exception for {Method} {Path}",
            context.Request.Method, context.Request.Path);

        // Determine status code based on exception type
        var (statusCode, message) = ex switch
        {
            UnauthorizedAccessException => (401, "Unauthorized access"),
            KeyNotFoundException => (404, ex.Message),
            ArgumentException => (400, ex.Message),
            InvalidOperationException => (400, ex.Message),
            _ => (500, "An unexpected error occurred")
        };

        // In development, expose the full exception detail
        // In production, hide internal details for security
        var details = _env.IsDevelopment()
            ? $"{ex.Message}\n{ex.StackTrace}"
            : "Please contact support if this persists.";

        var response = new ApiResponse<object>
        {
            Success = false,
            Result = null,
            UnauthorizedRequest = statusCode is 401 or 403,
            Message = message,
            Error = new ApiError { Code = statusCode, Details = details }
        };

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}