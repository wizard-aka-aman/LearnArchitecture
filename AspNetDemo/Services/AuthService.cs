// ============================================================
// Services/AuthService.cs
//
// WHY A SERVICE LAYER?
// Controllers should only:
//   1. Receive the HTTP request
//   2. Validate input
//   3. Call a service
//   4. Return the result
//
// The actual business logic (verify password, generate token)
// lives in a Service. This makes your code:
//   - Testable (you can unit test services without HTTP)
//   - Reusable (multiple controllers can call the same service)
//   - Clean (controller code stays short and readable)
// ============================================================

namespace AspNetDemo.Services;

using Microsoft.EntityFrameworkCore;
using AspNetDemo.Data;
using AspNetDemo.Models;
using AspNetDemo.Models.Entities;
using AspNetDemo.Models.DTOs;
using BCrypt.Net;

public interface IAuthService
{
    Task<ApiResponse<AuthResponseDto>> RegisterAsync(RegisterDto dto);
    Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginDto dto);
    Task<ApiResponse<UserDto>> GetProfileAsync(int userId);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IJwtService _jwt;

    // Constructor injection — DI provides these
    public AuthService(AppDbContext db, IJwtService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<ApiResponse<AuthResponseDto>> RegisterAsync(RegisterDto dto)
    {
        // Check for duplicate email
        if (await _db.Users.AnyAsync(u => u.Email == dto.Email.ToLower()))
            return ApiResponse<AuthResponseDto>.Fail("Email already registered", 409);

        // WHY BCrypt?
        // Never store plain-text passwords!
        // BCrypt automatically adds a random "salt" and hashes the password.
        // Even if someone dumps your database, they can't recover passwords.
        var user = new User
        {
            Name = dto.Name,
            Email = dto.Email.ToLower().Trim(),
            PasswordHash = BCrypt.HashPassword(dto.Password),
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        // Assign default "User" role
        var userRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "User");
        if (userRole is not null)
        {
            _db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = userRole.Id });
            await _db.SaveChangesAsync();
        }

        var roles = new List<string> { "User" };
        var token = _jwt.GenerateToken(user, roles);

        return ApiResponse<AuthResponseDto>.Created(new AuthResponseDto
        {
            Token = token,
            User = MapToDto(user, roles)
        }, "Registration successful");
    }

    public async Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginDto dto)
    {
        // Load user with roles (Include = JOIN in SQL)
        var user = await _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == dto.Email.ToLower());

        if (user is null)
            // WHY "Invalid credentials" not "User not found"?
            // Security: Don't reveal which part was wrong!
            return ApiResponse<AuthResponseDto>.Fail("Invalid email or password", 401);

        if (!user.IsActive)
            return ApiResponse<AuthResponseDto>.Fail("Account is deactivated", 403);

        // WHY BCrypt.Verify?
        // Compares the plain-text password against the stored hash.
        // This is safe — BCrypt extracts the salt from the hash automatically.
        if (!BCrypt.Verify(dto.Password, user.PasswordHash))
            return ApiResponse<AuthResponseDto>.Fail("Invalid email or password", 401);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var token = _jwt.GenerateToken(user, roles);

        return ApiResponse<AuthResponseDto>.Ok(new AuthResponseDto
        {
            Token = token,
            User = MapToDto(user, roles)
        }, "Login successful");
    }

    public async Task<ApiResponse<UserDto>> GetProfileAsync(int userId)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null)
            return ApiResponse<UserDto>.NotFound("User");

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        return ApiResponse<UserDto>.Ok(MapToDto(user, roles));
    }

    private static UserDto MapToDto(User user, List<string> roles) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        Roles = roles,
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt
    };
}
