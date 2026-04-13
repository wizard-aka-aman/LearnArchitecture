// ============================================================
// Filters/ApiResponseFilter.cs
//
// WHY A FILTER (not middleware)?
// Filters have access to action metadata — they know WHICH
// controller and action is running. They can read attributes,
// check return types, and access the ActionResult.
//
// WHAT THIS FILTER DOES:
// Your controllers return plain objects like:
//    return Ok(product);
//    return NotFound();
//
// This filter intercepts those results and WRAPS them in
// ApiResponse<T> automatically, so every response follows
// your standard format.
//
// Controllers stay clean — they just return their data.
// The filter handles the wrapping for everyone.
// ============================================================

namespace AspNetDemo.Filters;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using AspNetDemo.Models;

public class ApiResponseFilter : IActionFilter
{
    // ── Called BEFORE the action runs ──
    // (We don't need to do anything here, but it's available)
    public void OnActionExecuting(ActionExecutingContext context) { }

    // ── Called AFTER the action runs ──
    public void OnActionExecuted(ActionExecutedContext context)
    {
        // If an exception was thrown, our GlobalExceptionMiddleware handles it
        // Don't interfere with exception flow
        if (context.Exception is not null) return;

        // If the result is already an ApiResponse, don't double-wrap it
        if (context.Result is ObjectResult { Value: ApiResponse<object> }) return;

        // Wrap the result based on what the controller returned
        context.Result = context.Result switch
        {
            // Controller returned Ok(data) → 200 success
            OkObjectResult ok => new ObjectResult(ApiResponse<object>.Ok(ok.Value!))
            {
                StatusCode = 200
            },

            // Controller returned Created(data) → 201 created
            CreatedAtActionResult created => new ObjectResult(ApiResponse<object>.Created(created.Value!))
            {
                StatusCode = 201
            },

            // Controller returned NotFound() → 404
            NotFoundObjectResult notFound => new ObjectResult(
                ApiResponse<object>.NotFound(notFound.Value?.ToString() ?? "Resource"))
            {
                StatusCode = 404
            },

            // Controller returned BadRequest(...) → 400
            BadRequestObjectResult bad => new ObjectResult(
                ApiResponse<object>.Fail(bad.Value?.ToString() ?? "Bad request", 400))
            {
                StatusCode = 400
            },

            // Controller returned NoContent() → wrap as success with no data
            NoContentResult => new ObjectResult(ApiResponse<object>.Ok(null!, "Operation completed"))
            {
                StatusCode = 200
            },

            // Anything else — pass through unchanged
            _ => context.Result
        };
    }
}

