// ============================================================
// Controllers/AuthController.cs
//
// NOTICE: No [Authorize] attribute on this controller!
// WHY? These endpoints (login, register) must be PUBLIC.
// We use [AllowAnonymous] to OPT OUT of the global auth policy
// configured in Program.cs (RequireAuthorization).
//
// The controller only does 3 things:
//   1. Validate the incoming DTO (ModelState check)
//   2. Call the service
//   3. Return the result
//
// ALL business logic is in AuthService.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AspNetDemo.Models.DTOs;
using AspNetDemo.Services;

namespace AspNetDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    /// <summary>Register a new user</summary>
    [AllowAnonymous] // Opt out of global auth requirement
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        // WHY ModelState.IsValid?
        // The [Required], [EmailAddress] etc. attributes on the DTO
        // are automatically checked before this code runs.
        // If invalid, we return the validation errors immediately.
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _authService.RegisterAsync(dto);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Login and receive a JWT token</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _authService.LoginAsync(dto);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    /// <summary>Get currently logged-in user's profile (requires auth)</summary>
    // WHY no [Authorize] here?
    // Because in Program.cs we called .RequireAuthorization("AuthenticatedUser")
    // on ALL routes. This endpoint is protected by that global rule.
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        // Extract userId from JWT claims
        // HttpContext.User is populated by the JWT middleware
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var result = await _authService.GetProfileAsync(userId.Value);
        return result.Success ? Ok(result) : NotFound(result);
    }

    // ── Helper: Extract user ID from JWT claims ──
    // We use this instead of [FromRoute] userId because we want
    // the LOGGED IN user's ID — not whatever someone puts in the URL.
    private int? GetCurrentUserId()
    {
        var claim = User.FindFirst("sub") ?? User.FindFirst("userId");
        return claim is not null && int.TryParse(claim.Value, out var id) ? id : null;
    }
}