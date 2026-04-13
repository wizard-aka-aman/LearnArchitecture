
// ============================================================
// Controllers/ProductsController.cs
//
// NOTICE: No role-based attributes here!
// The route-level policy requirements are set in Program.cs
// using endpoint metadata — centralised, not scattered.
//
// Each action method is PURE business logic:
// receive request → call service → return result.
// ============================================================

using AspNetDemo.Models.DTOs;
using AspNetDemo.Models.Entities;
using AspNetDemo.Services;
using Microsoft.AspNetCore.Mvc;

namespace AspNetDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService) => _productService = productService;

    // ── GET /api/products?page=1&pageSize=10&search=laptop ──
    // Any authenticated user can read products
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? category = null)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100; // Prevent abuse

        var result = await _productService.GetAllAsync(page, pageSize, search, category);
        return Ok(result);
    }

    // ── GET /api/products/5 ──
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _productService.GetByIdAsync(id);
        return result.Success ? Ok(result) : NotFound(result);
    }

    // ── POST /api/products ──
    // Only Admin and Manager can create products
    // This policy is enforced via route metadata in Program.cs,
    // OR you can use RequireAuthorization directly:
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var result = await _productService.CreateAsync(dto, userId.Value);
        return result.Success ? CreatedAtAction(nameof(GetById), new { id = result.Result?.Id }, result)
                              : BadRequest(result);
    }

    // ── PUT /api/products/5 ──
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var result = await _productService.UpdateAsync(id, dto);
        return result.Success ? Ok(result) : NotFound(result);
    }

    // ── DELETE /api/products/5 ──
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _productService.DeleteAsync(id);
        return result.Success ? Ok(result) : NotFound(result);
    }

    private int? GetCurrentUserId()
    {
        var claim = User.FindFirst("sub") ?? User.FindFirst("userId");
        return claim is not null && int.TryParse(claim.Value, out var id) ? id : null;
    }
}
