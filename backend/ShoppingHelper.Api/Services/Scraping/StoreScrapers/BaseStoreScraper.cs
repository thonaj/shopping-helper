using HtmlAgilityPack;
using Microsoft.EntityFrameworkCore;
using ShoppingHelper.Api.Data;
using ShoppingHelper.Api.Models;

namespace ShoppingHelper.Api.Services.Scraping.StoreScrapers;

/// <summary>
/// Abstract base class for store-specific scrapers.
/// Each store scraper implements how to search and parse product/price data.
/// </summary>
public abstract class BaseStoreScraper
{
    protected readonly HttpClient HttpClient;
    protected readonly AppDbContext Context;
    protected readonly ILogger Logger;

    protected BaseStoreScraper(HttpClient httpClient, AppDbContext context, ILogger logger)
    {
        HttpClient = httpClient;
        Context = context;
        Logger = logger;
    }

    /// <summary>
    /// The store name this scraper handles (e.g., "Walmart").
    /// </summary>
    public abstract string StoreName { get; }

    /// <summary>
    /// The base URL for the store's website search.
    /// </summary>
    protected abstract string SearchUrlTemplate { get; }

    /// <summary>
    /// Scrapes products for a given search term and category.
    /// Returns a list of (product name, price) tuples found.
    /// </summary>
    public abstract Task<List<(string ProductName, decimal Price)>> ScrapeSearchTermAsync(
        string searchTerm, int categoryId, CancellationToken cancellationToken);

    /// <summary>
    /// Parses a price string like "$3.48" or "3.48" into a decimal.
    /// </summary>
    protected decimal ParsePrice(string? priceText)
    {
        if (string.IsNullOrWhiteSpace(priceText))
            return 0m;

        // Remove currency symbols and whitespace
        var cleaned = new string(priceText
            .Where(c => char.IsDigit(c) || c == '.' || c == '-')
            .ToArray());

        if (decimal.TryParse(cleaned, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var result))
        {
            return result;
        }

        return 0m;
    }

    /// <summary>
    /// Saves scraped products and prices to the database.
    /// Skips duplicates (by product name within the same store).
    /// </summary>
    public async Task SaveResultsAsync(
        int storeId,
        int categoryId,
        List<(string ProductName, decimal Price)> results,
        CancellationToken cancellationToken)
    {
        foreach (var (productName, price) in results)
        {
            if (string.IsNullOrWhiteSpace(productName) || price <= 0)
                continue;

            // Find or create the product
            var product = await Context.Products
                .FirstOrDefaultAsync(p => p.Name == productName, cancellationToken);

            if (product == null)
            {
                product = new Product
                {
                    Name = productName,
                    CategoryId = categoryId
                };
                Context.Products.Add(product);
                await Context.SaveChangesAsync(cancellationToken);
            }

            // Check if a price already exists for this store+product
            var existingPrice = await Context.Prices
                .FirstOrDefaultAsync(p => p.StoreId == storeId && p.ProductId == product.Id,
                    cancellationToken);

            if (existingPrice != null)
            {
                // Update existing price
                existingPrice.Amount = price;
                existingPrice.LastUpdated = DateTime.UtcNow;
            }
            else
            {
                Context.Prices.Add(new Price
                {
                    StoreId = storeId,
                    ProductId = product.Id,
                    Amount = price,
                    LastUpdated = DateTime.UtcNow
                });
            }

            await Context.SaveChangesAsync(cancellationToken);
        }
    }
}
