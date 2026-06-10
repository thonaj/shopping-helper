using ShoppingHelper.Api.Data;
using ShoppingHelper.Api.DTOs;
using ShoppingHelper.Api.Models;
using ShoppingHelper.Api.Services.Scraping.StoreScrapers;

namespace ShoppingHelper.Api.Services.Scraping;

/// <summary>
/// Orchestrates scraping across multiple stores and categories.
/// Manages scrape state and coordinates store-specific scrapers.
/// </summary>
public class ScraperService : IScraperService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ScraperService> _logger;
    private readonly ScrapeLogger _scrapeLogger = new();

    private ScrapeStatusDto _currentStatus = new()
    {
        IsRunning = false,
        StoreStatuses = new List<StoreScrapeStatusDto>()
    };

    private readonly object _lock = new();

    // Maximum depth for recursive product discovery
    private const int MaxDiscoveryDepth = 3;
    // Maximum additional search terms to generate per category
    private const int MaxDiscoveredTerms = 10;
    // Maximum predefined terms to search per category
    private const int MaxPredefinedTerms = 5;

    public ScraperService(IServiceProvider serviceProvider, ILogger<ScraperService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public ScrapeLogger GetLogger() => _scrapeLogger;

    public async Task<ScrapeStatusDto> StartScrapeAsync(ScrapeRequestDto request)
    {
        lock (_lock)
        {
            if (_currentStatus.IsRunning)
                return _currentStatus;

            _currentStatus = new ScrapeStatusDto
            {
                IsRunning = true,
                LastScrapeTime = DateTime.UtcNow,
                StoreStatuses = new List<StoreScrapeStatusDto>()
            };
        }

        _scrapeLogger.Clear();
        _scrapeLogger.Info("SYSTEM", "", "=== Scraping job started ===");
        _scrapeLogger.Info("SYSTEM", "", $"Mode: {request.Mode}");
        _scrapeLogger.Info("SYSTEM", "", $"Stores: {request.StoreIds.Count}, Categories: {request.CategoryIds.Count}");

        // Run scraping in the background
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                // Determine which stores to scrape
                var stores = request.StoreIds.Count > 0
                    ? context.Stores.Where(s => request.StoreIds.Contains(s.Id)).ToList()
                    : context.Stores.ToList();

                // Determine which categories to scrape
                var categories = request.CategoryIds.Count > 0
                    ? context.Categories.Where(c => request.CategoryIds.Contains(c.Id)).ToList()
                    : context.Categories.Where(c => c.IsEnabled).ToList();

                _scrapeLogger.Info("SYSTEM", "", $"Found {stores.Count} stores and {categories.Count} categories to scrape");

                var totalProducts = 0;

                foreach (var store in stores)
                {
                    var storeStatus = new StoreScrapeStatusDto
                    {
                        StoreId = store.Id,
                        StoreName = store.Name,
                        LastScrapeTime = DateTime.UtcNow,
                        ProductsFound = 0
                    };

                    _scrapeLogger.Info(store.Name, "", $"Starting scrape for {store.Name}...");

                    try
                    {
                        // Get the appropriate scraper for this store
                        var scraper = GetScraperForStore(store.Name, scope);
                        if (scraper == null)
                        {
                            var msg = $"No scraper implemented for {store.Name}";
                            storeStatus.Error = msg;
                            _scrapeLogger.Warn(store.Name, "", msg);
                            lock (_lock)
                                _currentStatus.StoreStatuses.Add(storeStatus);
                            continue;
                        }

                        _scrapeLogger.Info(store.Name, "", $"Using scraper: {scraper.GetType().Name}");

                        var storeProducts = 0;

                        foreach (var category in categories)
                        {
                            var searchTerms = CategoryConfig.GetTermsForCategory(category.Name);
                            if (searchTerms.Count == 0)
                            {
                                _scrapeLogger.Warn(store.Name, category.Name, "No search terms configured");
                                continue;
                            }

                            _scrapeLogger.Info(store.Name, category.Name, $"Searching {searchTerms.Count} predefined terms...");

                            // Track all terms we've already searched to avoid duplicates
                            var searchedTerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                            var discoveredTerms = new List<string>();

                            // Phase 1: Search with predefined terms from CategoryConfig
                            var termsToSearch = searchTerms.Take(MaxPredefinedTerms).ToList();
                            foreach (var term in termsToSearch)
                            {
                                searchedTerms.Add(term);
                                var (termProducts, termDiscovered) = await SearchAndSaveAsync(
                                    scraper, store, category, term, searchedTerms);
                                storeProducts += termProducts;
                                discoveredTerms.AddRange(termDiscovered);
                            }

                            // Phase 2: Use existing products in the DB as additional search terms
                            // This ensures we build on what we already know about
                            var existingProductNames = context.Products
                                .Where(p => p.CategoryId == category.Id)
                                .Select(p => p.Name)
                                .ToList();

                            if (existingProductNames.Count > 0)
                            {
                                _scrapeLogger.Info(store.Name, category.Name,
                                    $"Found {existingProductNames.Count} existing products in DB to use for discovery");

                                foreach (var productName in existingProductNames)
                                {
                                    var keywords = ExtractSearchTermsFromProductName(productName);
                                    foreach (var keyword in keywords)
                                    {
                                        if (!searchedTerms.Contains(keyword))
                                        {
                                            discoveredTerms.Add(keyword);
                                        }
                                    }
                                }
                            }

                            // Phase 3: Use discovered product names to find more products
                            if (discoveredTerms.Count > 0)
                            {
                                _scrapeLogger.Info(store.Name, category.Name,
                                    $"Product discovery: {discoveredTerms.Count} new terms available to search");

                                var discoveryDepth = 0;
                                var currentDiscovered = discoveredTerms
                                    .Where(t => !searchedTerms.Contains(t))
                                    .Take(MaxDiscoveredTerms)
                                    .ToList();

                                while (currentDiscovered.Count > 0 && discoveryDepth < MaxDiscoveryDepth)
                                {
                                    discoveryDepth++;
                                    _scrapeLogger.Info(store.Name, category.Name,
                                        $"Discovery depth {discoveryDepth}: searching {currentDiscovered.Count} new terms...");

                                    var newDiscoveredTerms = new List<string>();

                                    foreach (var term in currentDiscovered)
                                    {
                                        searchedTerms.Add(term);
                                        var (termProducts, termDiscovered) = await SearchAndSaveAsync(
                                            scraper, store, category, term, searchedTerms);
                                        storeProducts += termProducts;
                                        newDiscoveredTerms.AddRange(termDiscovered);
                                    }

                                    // Prepare next depth level
                                    currentDiscovered = newDiscoveredTerms
                                        .Where(t => !searchedTerms.Contains(t))
                                        .Take(MaxDiscoveredTerms)
                                        .ToList();
                                }

                                if (discoveryDepth >= MaxDiscoveryDepth)
                                {
                                    _scrapeLogger.Info(store.Name, category.Name,
                                        $"Reached max discovery depth ({MaxDiscoveryDepth})");
                                }
                            }
                        }


                        storeStatus.ProductsFound = storeProducts;
                        totalProducts += storeProducts;

                        _scrapeLogger.Success(store.Name, "", $"Completed: {storeProducts} products found");

                        _logger.LogInformation(
                            "Scraped {Store}: {Count} products found",
                            store.Name, storeProducts);
                    }
                    catch (Exception ex)
                    {
                        storeStatus.Error = ex.Message;
                        _scrapeLogger.Error(store.Name, "", $"Error: {ex.Message}");
                        _logger.LogError(ex, "Error scraping {Store}", store.Name);
                    }

                    lock (_lock)
                        _currentStatus.StoreStatuses.Add(storeStatus);
                }

                lock (_lock)
                {
                    _currentStatus.IsRunning = false;
                    _currentStatus.TotalProductsFound = totalProducts;
                }

                _scrapeLogger.Info("SYSTEM", "", $"=== Scraping job completed: {totalProducts} total products found ===");
            }
            catch (Exception ex)
            {
                _scrapeLogger.Error("SYSTEM", "", $"Fatal error: {ex.Message}");
                _logger.LogError(ex, "Scraping job failed");
                lock (_lock)
                {
                    _currentStatus.IsRunning = false;
                }
            }
        });

        return _currentStatus;
    }

    public Task<ScrapeStatusDto> GetStatusAsync()
    {
        lock (_lock)
        {
            return Task.FromResult(_currentStatus);
        }
    }

    /// <summary>
    /// Searches for a term, saves results, and extracts new discovery terms from product names.
    /// Returns (productsFound, discoveredTerms).
    /// </summary>
    private async Task<(int ProductsFound, List<string> DiscoveredTerms)> SearchAndSaveAsync(
        BaseStoreScraper scraper,
        Models.Store store,
        Models.Category category,
        string searchTerm,
        HashSet<string> alreadySearchedTerms)
    {
        var discoveredTerms = new List<string>();

        _scrapeLogger.Info(store.Name, category.Name, $"Searching for '{searchTerm}'...");

        var results = await scraper.ScrapeSearchTermAsync(
            searchTerm, category.Id, CancellationToken.None);

        if (results.Count > 0)
        {
            _scrapeLogger.Success(store.Name, category.Name, $"Found {results.Count} products for '{searchTerm}'");
            foreach (var (name, price) in results)
            {
                _scrapeLogger.ProductFound(store.Name, name, price);

                // Extract meaningful keywords from product names for further discovery
                var keywords = ExtractSearchTermsFromProductName(name);
                foreach (var keyword in keywords)
                {
                    if (!alreadySearchedTerms.Contains(keyword))
                    {
                        discoveredTerms.Add(keyword);
                    }
                }
            }
        }
        else
        {
            _scrapeLogger.Warn(store.Name, category.Name, $"No results for '{searchTerm}'");
        }

        await scraper.SaveResultsAsync(
            store.Id, category.Id, results, CancellationToken.None);

        // Small delay to be respectful to the website
        await Task.Delay(1000);

        return (results.Count, discoveredTerms);
    }

    /// <summary>
    /// Extracts meaningful search terms from a product name.
    /// Removes brand names, sizes, quantities, and generic descriptors
    /// to find the core product type for further discovery.
    /// </summary>
    private List<string> ExtractSearchTermsFromProductName(string productName)
    {
        var terms = new List<string>();

        if (string.IsNullOrWhiteSpace(productName))
            return terms;

        // Remove common prefixes like brand names (first word is often a brand)
        var parts = productName.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);

        // Skip the first word (likely a brand) and look for meaningful product descriptors
        // e.g., "Horizon Large Organic Omega 3 Brown Eggs" -> "organic eggs", "brown eggs"
        // e.g., "Eggland's Best Cage Free Large Brown Eggs" -> "cage free eggs", "brown eggs"

        // Find the core product type (usually the last few words)
        var productTypeWords = new List<string>();
        foreach (var part in parts)
        {
            var clean = part.Trim().TrimEnd(',').TrimEnd('.');
            if (clean.Length > 2) // Skip short words/abbreviations
            {
                productTypeWords.Add(clean.ToLowerInvariant());
            }
        }

        // Generate search terms from the last 2-3 words (the product type)
        if (productTypeWords.Count >= 2)
        {
            // Last 2 words as a phrase
            var lastTwo = string.Join(" ", productTypeWords.TakeLast(2));
            if (!string.IsNullOrWhiteSpace(lastTwo))
                terms.Add(lastTwo);

            // Last 3 words as a phrase (if available)
            if (productTypeWords.Count >= 3)
            {
                var lastThree = string.Join(" ", productTypeWords.TakeLast(3));
                if (!string.IsNullOrWhiteSpace(lastThree))
                    terms.Add(lastThree);
            }
        }
        else if (productTypeWords.Count == 1)
        {
            terms.Add(productTypeWords[0]);
        }

        // Also try to extract just the product type (last word that's not a size/quantity)
        if (productTypeWords.Count > 0)
        {
            var lastWord = productTypeWords.Last();
            // Skip size/quantity words
            var sizeWords = new HashSet<string> { "oz", "lb", "lbs", "pack", "count", "ea", "ct", "dozen", "gallon", "quart", "pint" };
            if (!sizeWords.Contains(lastWord) && lastWord.Length > 2)
            {
                // Find the meaningful noun before the last word
                for (int i = productTypeWords.Count - 2; i >= 0; i--)
                {
                    if (!sizeWords.Contains(productTypeWords[i]) && productTypeWords[i].Length > 2)
                    {
                        terms.Add($"{productTypeWords[i]} {lastWord}");
                        break;
                    }
                }
            }
        }

        // Deduplicate and limit
        return terms
            .Distinct()
            .Take(2) // Max 2 discovery terms per product
            .ToList();
    }

    private BaseStoreScraper? GetScraperForStore(string storeName, IServiceScope scope)
    {
        var httpClientFactory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();

        var httpClient = httpClientFactory.CreateClient("ScraperClient");

        return storeName.ToLower() switch
        {
            "walmart" => new WalmartScraper(httpClient, context, loggerFactory.CreateLogger<WalmartScraper>(), _scrapeLogger),
            // Future: add more store scrapers here
            // "target" => new TargetScraper(httpClient, context, loggerFactory.CreateLogger<TargetScraper>()),
            // "kroger" => new KrogerScraper(httpClient, context, loggerFactory.CreateLogger<KrogerScraper>()),
            _ => null
        };
    }
}
