// ============================================================
// Services/ProductService.cs
//
// WHY: All product CRUD business logic lives here.
// The controller just calls these methods.
// If tomorrow you need to add caching or events on create,
// you add it here — the controller doesn't change.
// ============================================================

namespace AspNetDemo.Services;

using Microsoft.EntityFrameworkCore;
using AspNetDemo.Data;
using AspNetDemo.Models;
using AspNetDemo.Models.Entities;
using AspNetDemo.Models.DTOs;

public interface IProductService
{
    Task<ApiResponse<PagedResult<ProductDto>>> GetAllAsync(int page, int pageSize, string? search, string? category);
    Task<ApiResponse<ProductDto>> GetByIdAsync(int id);
    Task<ApiResponse<ProductDto>> CreateAsync(CreateProductDto dto, int createdById);
    Task<ApiResponse<ProductDto>> UpdateAsync(int id, UpdateProductDto dto);
    Task<ApiResponse<bool>> DeleteAsync(int id);
}

public class ProductService : IProductService
{
    private readonly AppDbContext _db;

    public ProductService(AppDbContext db) => _db = db;

    // ── READ ALL (with pagination and search) ──
    public async Task<ApiResponse<PagedResult<ProductDto>>> GetAllAsync(
        int page, int pageSize, string? search, string? category)
    {
        // Start with a queryable (no SQL executed yet — it's deferred)
        var query = _db.Products.AsQueryable();

        // Apply filters if provided
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p =>
                p.Name.Contains(search) || p.Description.Contains(search));

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);

        // Count BEFORE pagination (for TotalPages calculation)
        var totalCount = await query.CountAsync();

        // Apply pagination — Skip/Take generates OFFSET/FETCH in SQL
        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => MapToDto(p))
            .ToListAsync();

        return ApiResponse<PagedResult<ProductDto>>.Ok(new PagedResult<ProductDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    // ── READ ONE ──
    public async Task<ApiResponse<ProductDto>> GetByIdAsync(int id)
    {
        // WHY FirstOrDefaultAsync not FindAsync?
        // FindAsync checks the EF cache first (good for single PK lookups)
        // but doesn't support .Include(). FirstOrDefaultAsync always hits DB.
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);

        return product is null
            ? ApiResponse<ProductDto>.NotFound("Product")
            : ApiResponse<ProductDto>.Ok(MapToDto(product));
    }

    // ── CREATE ──
    public async Task<ApiResponse<ProductDto>> CreateAsync(CreateProductDto dto, int createdById)
    {
        // Check for duplicate product name
        if (await _db.Products.AnyAsync(p => p.Name == dto.Name))
            return ApiResponse<ProductDto>.Fail($"A product named '{dto.Name}' already exists", 409);

        var product = new Product
        {
            Name = dto.Name.Trim(),
            Description = dto.Description.Trim(),
            Price = dto.Price,
            Stock = dto.Stock,
            Category = dto.Category,
            CreatedById = createdById,
            CreatedAt = DateTime.UtcNow
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        return ApiResponse<ProductDto>.Created(MapToDto(product), "Product created successfully");
    }

    // ── UPDATE (partial update — only provided fields change) ──
    public async Task<ApiResponse<ProductDto>> UpdateAsync(int id, UpdateProductDto dto)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return ApiResponse<ProductDto>.NotFound("Product");

        // WHY null checks?
        // UpdateProductDto uses nullable types.
        // If the client sends null for a field, we DON'T update it.
        // This is a "PATCH" approach — only change what's provided.
        if (dto.Name is not null) product.Name = dto.Name.Trim();
        if (dto.Description is not null) product.Description = dto.Description.Trim();
        if (dto.Price is not null) product.Price = dto.Price.Value;
        if (dto.Stock is not null) product.Stock = dto.Stock.Value;
        if (dto.Category is not null) product.Category = dto.Category;

        product.UpdatedAt = DateTime.UtcNow;

        // EF Core tracks changes automatically — just call SaveChanges
        await _db.SaveChangesAsync();

        return ApiResponse<ProductDto>.Ok(MapToDto(product), "Product updated successfully");
    }

    // ── DELETE (soft delete) ──
    public async Task<ApiResponse<bool>> DeleteAsync(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return ApiResponse<bool>.NotFound("Product");

        // WHY soft delete?
        // Physical deletion loses audit history and can break foreign keys.
        // Soft delete just marks the record as deleted — it's still in the DB.
        // The HasQueryFilter in AppDbContext automatically hides these records.
        product.IsDeleted = true;
        product.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return ApiResponse<bool>.Ok(true, "Product deleted successfully");
    }

    // Mapping method — convert Entity → DTO
    private static ProductDto MapToDto(Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Description = p.Description,
        Price = p.Price,
        Stock = p.Stock,
        Category = p.Category,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt
    };
}
