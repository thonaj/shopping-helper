using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoppingHelper.Api.Data;
using ShoppingHelper.Api.DTOs;
using ShoppingHelper.Api.Services;

namespace ShoppingHelper.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ShoppingController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IPriceOptimizationService _optimizationService;

    public ShoppingController(AppDbContext context, IPriceOptimizationService optimizationService)
    {
        _context = context;
        _optimizationService = optimizationService;
    }

    /// <summary>
    /// GET /api/shopping/stores
    /// Returns all available grocery stores.
    /// </summary>
    [HttpGet("stores")]
    public async Task<ActionResult<List<StoreDto>>> GetStores()
    {
        var stores = await _context.Stores
            .OrderBy(s => s.Name)
            .Select(s => new StoreDto
            {
                Id = s.Id,
                Name = s.Name,
                LogoUrl = s.LogoUrl,
                WebsiteUrl = s.WebsiteUrl
            })
            .ToListAsync();

        return Ok(stores);
    }

    /// <summary>
    /// GET /api/shopping/categories
    /// Returns all product categories.
    /// </summary>
    [HttpGet("categories")]
    public async Task<ActionResult<List<CategoryDto>>> GetCategories()
    {
        var categories = await _context.Categories
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                IsEnabled = c.IsEnabled
            })
            .ToListAsync();

        return Ok(categories);
    }

    /// <summary>
    /// GET /api/shopping/products
    /// Returns all products, optionally filtered by category.
    /// </summary>
    [HttpGet("products")]
    public async Task<ActionResult<List<object>>> GetProducts([FromQuery] int? categoryId)
    {
        var query = _context.Products
            .Include(p => p.Category)
            .AsQueryable();

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        var products = await query
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.CategoryId,
                CategoryName = p.Category.Name
            })
            .ToListAsync();

        return Ok(products);
    }

    /// <summary>
    /// GET /api/shopping/products/search?q=milk
    /// Searches products by name and returns matches with prices, scored by relevance.
    /// </summary>
    [HttpGet("products/search")]
    public async Task<ActionResult<List<ProductSearchResultDto>>> SearchProducts([FromQuery] string q)
    {
        if (string.IsNullOrWhiteSpace(q))
            return Ok(new List<ProductSearchResultDto>());

        var query = q.Trim().ToLower();

        // Get all products matching the search term
        var products = await _context.Products
            .Include(p => p.Category)
            .Where(p => p.Name.ToLower().Contains(query))
            .ToListAsync();

        // Get the lowest price for each product across all stores
        var productIds = products.Select(p => p.Id).ToList();
        var lowestPrices = await _context.Prices
            .Where(p => productIds.Contains(p.ProductId))
            .GroupBy(p => p.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                LowestPrice = g.Min(p => p.Amount),
                StoreName = g.OrderBy(p => p.Amount).Select(p => p.Store.Name).FirstOrDefault()
            })
            .ToListAsync();

        var priceLookup = lowestPrices.ToDictionary(p => p.ProductId);

        // Score and return results
        var results = products.Select(p =>
        {
            var name = p.Name.ToLower();
            var score = 0;
            
            if (name == query) score = 100;
            else if (name.StartsWith(query)) score = 80;
            else if (System.Text.RegularExpressions.Regex.IsMatch(name, $@"\b{System.Text.RegularExpressions.Regex.Escape(query)}\b")) score = 60;
            else score = 40;

            priceLookup.TryGetValue(p.Id, out var priceInfo);

            return new ProductSearchResultDto
            {
                Id = p.Id,
                Name = p.Name,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.Name,
                LowestPrice = priceInfo?.LowestPrice,
                StoreName = priceInfo?.StoreName,
                Score = score
            };
        })
        .OrderByDescending(r => r.Score)
        .ThenBy(r => r.LowestPrice ?? 0)
        .ToList();

        return Ok(results);
    }

    /// <summary>
    /// POST /api/shopping/optimize
    /// Receives a list of items and selected stores, returns optimized breakdown.
    /// </summary>
    [HttpPost("optimize")]
    public async Task<ActionResult<OptimizedResultDto>> Optimize([FromBody] OptimizeRequestDto request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _optimizationService.OptimizeAsync(request);
        return Ok(result);
    }
}
