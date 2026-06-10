using Microsoft.EntityFrameworkCore;
using ShoppingHelper.Api.Data;
using ShoppingHelper.Api.DTOs;
using System.Text.RegularExpressions;

namespace ShoppingHelper.Api.Services;

public interface IPriceOptimizationService
{
    Task<OptimizedResultDto> OptimizeAsync(OptimizeRequestDto request);
}

public class PriceOptimizationService : IPriceOptimizationService
{
    private readonly AppDbContext _context;

    public PriceOptimizationService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<OptimizedResultDto> OptimizeAsync(OptimizeRequestDto request)
    {
        // Get all prices for selected stores
        var prices = await _context.Prices
            .Include(p => p.Store)
            .Include(p => p.Product)
            .Where(p => request.StoreIds.Contains(p.StoreId))
            .ToListAsync();

        // For each requested item, find the best matching product
        var assignments = new Dictionary<string, (int StoreId, string StoreName, string ProductName, decimal Price)>();

        foreach (var item in request.Items)
        {
            var trimmedItem = item.Trim().ToLower();
            
            // Find all matching products
            var matches = prices
                .Where(p => p.Product.Name.Trim().ToLower().Contains(trimmedItem))
                .ToList();

            if (matches.Count == 0) continue;

            // Score each match: prefer whole-word matches, then start-of-name matches
            var scored = matches.Select(p => {
                var name = p.Product.Name.Trim().ToLower();
                var score = 0;
                
                // Exact match gets highest score
                if (name == trimmedItem) score = 100;
                // Starts with the search term
                else if (name.StartsWith(trimmedItem)) score = 80;
                // Whole word match (surrounded by spaces or punctuation)
                else if (Regex.IsMatch(name, $@"\b{Regex.Escape(trimmedItem)}\b")) score = 60;
                // Contains the search term
                else score = 40;
                
                return (Price: p, Score: score);
            })
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.Price.Amount)
            .ToList();

            var best = scored.First().Price;
            assignments[item.Trim()] = (best.StoreId, best.Store.Name, best.Product.Name, best.Amount);
        }

        // Group by store
        var storeGroups = assignments
            .GroupBy(a => a.Value.StoreId)
            .Select(g => new StoreResultDto
            {
                StoreId = g.Key,
                StoreName = g.First().Value.StoreName,
                Items = g.Select(i => new ItemResultDto
                {
                    ItemName = i.Key,
                    MatchedProductName = i.Value.ProductName,
                    Price = i.Value.Price
                }).ToList(),
                Total = g.Sum(i => i.Value.Price)
            })
            .OrderByDescending(s => s.Total)
            .ToList();

        return new OptimizedResultDto
        {
            StoreResults = storeGroups,
            GrandTotal = storeGroups.Sum(s => s.Total)
        };
    }
}
