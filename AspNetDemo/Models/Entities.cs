
// ============================================================
// Models/Entities/ — Your database table shapes
// ============================================================

namespace AspNetDemo.Models.Entities;

/// <summary>
/// The Users table.
/// We store hashed passwords — NEVER plain text!
/// </summary>
public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty; // BCrypt hash
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property — EF Core uses this for JOINs
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty; // "Admin", "Manager", "User"
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

/// <summary>Join table for the many-to-many User ↔ Role relationship</summary>
public class UserRole
{
    public int UserId { get; set; }
    public int RoleId { get; set; }
    public User User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}

/// <summary>
/// The Products table.
/// Note: IsDeleted enables SOFT DELETES — records are never
/// physically removed, just marked as deleted.
/// The query filter in DbContext hides them automatically.
/// </summary>
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public string Category { get; set; } = string.Empty;
    public bool IsDeleted { get; set; } = false; // Soft delete
    public int CreatedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
