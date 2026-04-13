// ============================================================
// Middleware/RequestLoggingMiddleware.cs
//
// WHY MIDDLEWARE (not a filter)?
// Middleware runs for EVERY request — even ones that never
// reach a controller (like 404s, static files, etc.)
// Filters only run when a controller action is invoked.
// For logging, we want to capture everything, so middleware
// is the right choice.
//
// HOW IT WORKS:
// Think of middleware as layers of an onion.
// Each middleware wraps the next one.
// On the way IN  → logs the request
// Calls _next(context) → passes to next middleware
// On the way OUT → logs the response
// ============================================================

namespace AspNetDemo.Middleware;

using System.Diagnostics;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    // WHY constructor injection?
    // ASP.NET DI automatically provides these via the service container
    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString("N")[..8]; // Short ID for log correlation

        // ── BEFORE the controller runs (request phase) ──
        _logger.LogInformation(
            "[{RequestId}] → {Method} {Path}{Query}",
            requestId,
            context.Request.Method,
            context.Request.Path,
            context.Request.QueryString);

        // Pass control to the next middleware in the pipeline
        await _next(context);

        // ── AFTER the controller runs (response phase) ──
        stopwatch.Stop();
        var level = context.Response.StatusCode >= 400
            ? LogLevel.Warning
            : LogLevel.Information;

        _logger.Log(level,
            "[{RequestId}] ← {StatusCode} in {Elapsed}ms | User: {User}",
            requestId,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds,
            context.User?.Identity?.Name ?? "anonymous");
    }
}

