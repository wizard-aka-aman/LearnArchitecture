// ============================================================
// Data/AppDbContext.cs + Entity Models
//
// WHY ENTITY FRAMEWORK CORE?
// EF Core is an ORM (Object-Relational Mapper).
// You write C# classes (entities), and EF Core:
//   1. Creates the database tables for you (via migrations)
//   2. Handles SQL queries automatically
//   3. Tracks changes to objects and saves them
//
// You never write INSERT/UPDATE/DELETE SQL directly.
// ============================================================

namespace AspNetDemo.Data;

using AspNetDemo.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Data;
using System.Reflection.Emit;

/// <summary>
/// The database context — your window into the database.
/// DbSet<T> = a table. db.Products = the Products table.
/// </summary>
public class AppDbContext : DbContext
{
    // Constructor — DI passes the options (connection string etc.)
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // ── Tables ──
    public DbSet<User> Users { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<UserRole> UserRoles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Unique constraint on email
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Many-to-many: User ↔ Role via UserRole join table
        modelBuilder.Entity<UserRole>()
            .HasKey(ur => new { ur.UserId, ur.RoleId });

        modelBuilder.Entity<UserRole>()
            .HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId);

        modelBuilder.Entity<UserRole>()
            .HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId);

        // Soft delete filter — entities with IsDeleted=true are
        // automatically excluded from all queries
        modelBuilder.Entity<Product>()
            .HasQueryFilter(p => !p.IsDeleted);

        base.OnModelCreating(modelBuilder);
    }
}