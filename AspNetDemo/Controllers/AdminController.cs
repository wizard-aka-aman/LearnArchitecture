

// ============================================================
// Controllers/AdminController.cs
//
// This shows a controller that's ENTIRELY admin-only.
// In Program.cs, the route for this controller can be given
// the "AdminOnly" policy — no attribute needed here.
// ============================================================

using AspNetDemo.Data;
using AspNetDemo.Models;
using AspNetDemo.Models.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspNetDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminController(AppDbContext db) => _db = db;

    /// <summary>Get all users (Admin only — enforced globally)</summary>
    [HttpGet("users")]
    public async Task<IActionResult> GetAllUsers()
    {
        var users = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Select(u => new UserDto
            {
                Id = u.Id,
                Name = u.Name,
                Email = u.Email,
                Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList(),
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return Ok(ApiResponse<List<UserDto>>.Ok(users));
    }

    /// <summary>Toggle user active/inactive</summary>
    [HttpPatch("users/{id:int}/toggle-status")]
    public async Task<IActionResult> ToggleUserStatus(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user is null) return NotFound(ApiResponse<object>.NotFound("User"));

        user.IsActive = !user.IsActive;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(
            new { user.Id, user.IsActive },
            $"User {(user.IsActive ? "activated" : "deactivated")} successfully"));
    }
}