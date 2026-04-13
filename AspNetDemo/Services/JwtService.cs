

// ============================================================
// Services/JwtService.cs
//
// WHY JWT?
// JWT (JSON Web Token) is a self-contained token.
// After login, the server gives the client a signed token.
// The client sends this token with every request.
// The server validates the signature — no database lookup needed!
//
// A JWT has 3 parts: Header.Payload.Signature
// The payload contains "claims" — userId, email, roles.
// ============================================================

namespace AspNetDemo.Services;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using AspNetDemo.Models.Entities;

public interface IJwtService
{
    string GenerateToken(User user, List<string> roles);
    ClaimsPrincipal? ValidateToken(string token);
}

public class JwtService : IJwtService
{
    private readonly IConfiguration _config;

    public JwtService(IConfiguration config) => _config = config;

    public string GenerateToken(User user, List<string> roles)
    {
        var jwtSettings = _config.GetSection("JwtSettings");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Claims are the data embedded in the JWT payload
        // Angular can decode these client-side (but can't forge them — only the server can sign)
        var claims = new List<Claim>
        {
            new("sub",    user.Id.ToString()),    // Subject = user ID
            new("userId", user.Id.ToString()),    // Convenience duplicate
            new("email",  user.Email),
            new("name",   user.Name),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) // Unique token ID
        };

        // Add role claims — the auth middleware reads these for [Authorize(Roles="Admin")]
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(double.Parse(jwtSettings["ExpiryHours"] ?? "24")),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public ClaimsPrincipal? ValidateToken(string token)
    {
        try
        {
            var jwtSettings = _config.GetSection("JwtSettings");
            var handler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

            return handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings["Issuer"],
                ValidateAudience = true,
                ValidAudience = jwtSettings["Audience"],
                ClockSkew = TimeSpan.Zero
            }, out _);
        }
        catch { return null; }
    }
}