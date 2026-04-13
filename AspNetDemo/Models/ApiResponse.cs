// ============================================================
// Models/ApiResponse.cs
//
// WHY THIS EXISTS:
// Every API endpoint in your app returns this exact structure.
// Angular can rely on a consistent contract — it always checks
// response.success before using response.result.
// This is far better than different controllers returning
// different shapes.
// ============================================================

namespace AspNetDemo.Models;

/// <summary>
/// Standard API response wrapper.
/// Every endpoint returns this — whether success or failure.
/// </summary>
public class ApiResponse<T>
{
    // Did the operation succeed?
    public bool Success { get; set; }

    // The actual data (null on failure)
    public T? Result { get; set; }

    // Error details (null on success)
    public ApiError? Error { get; set; }

    // True when auth failed (401/403) — Angular can redirect to login
    public bool UnauthorizedRequest { get; set; }

    // Human-readable message for toasts/notifications
    public string? Message { get; set; }

    // ─────────────────────────────────────────────
    // FACTORY METHODS — These keep your controllers clean.
    // Instead of constructing the object manually every time,
    // you call ApiResponse.Ok(data) or ApiResponse.Fail("msg")
    // ─────────────────────────────────────────────

    /// <summary>200 OK — returns data</summary>
    public static ApiResponse<T> Ok(T data, string? message = null) => new()
    {
        Success = true,
        Result = data,
        UnauthorizedRequest = false,
        Message = message
    };

    /// <summary>201 Created</summary>
    public static ApiResponse<T> Created(T data, string? message = "Created successfully") => new()
    {
        Success = true,
        Result = data,
        UnauthorizedRequest = false,
        Message = message
    };

    /// <summary>Validation or business logic failure</summary>
    public static ApiResponse<T> Fail(string message, int code = 400, string? details = null) => new()
    {
        Success = false,
        UnauthorizedRequest = false,
        Message = message,
        Error = new ApiError { Code = code, Details = details ?? message }
    };

    /// <summary>404 Not Found</summary>
    public static ApiResponse<T> NotFound(string entity) => new()
    {
        Success = false,
        UnauthorizedRequest = false,
        Message = $"{entity} not found",
        Error = new ApiError { Code = 404, Details = $"{entity} not found" }
    };

    /// <summary>401 Unauthorized — triggers Angular auth guard</summary>
    public static ApiResponse<T> Unauthorized(string message = "Unauthorized") => new()
    {
        Success = false,
        UnauthorizedRequest = true,
        Message = message,
        Error = new ApiError { Code = 401, Details = message }
    };

    /// <summary>403 Forbidden — authenticated but wrong role</summary>
    public static ApiResponse<T> Forbidden(string message = "Forbidden") => new()
    {
        Success = false,
        UnauthorizedRequest = true,
        Message = message,
        Error = new ApiError { Code = 403, Details = message }
    };

    /// <summary>500 Server Error</summary>
    public static ApiResponse<T> ServerError(string details) => new()
    {
        Success = false,
        UnauthorizedRequest = false,
        Message = "An internal error occurred",
        Error = new ApiError { Code = 500, Details = details }
    };
}

public class ApiError
{
    public int Code { get; set; }
    public string Details { get; set; } = string.Empty;
}

// ─────────────────────────────────────────────
// Example of what Angular receives:
//
// SUCCESS:
// {
//   "success": true,
//   "result": { "id": 1, "name": "Laptop" },
//   "error": null,
//   "unauthorizedRequest": false,
//   "message": "Product created successfully"
// }
//
// FAILURE:
// {
//   "success": false,
//   "result": null,
//   "error": { "code": 404, "details": "Product not found" },
//   "unauthorizedRequest": false,
//   "message": "Product not found"
// }
//
// AUTH FAILURE:
// {
//   "success": false,
//   "result": null,
//   "error": { "code": 401, "details": "Unauthorized" },
//   "unauthorizedRequest": true,
//   "message": "You must be logged in"
// }
// ─────────────────────────────────────────────