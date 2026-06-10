using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using ShoppingHelper.Api.Data;

namespace ShoppingHelper.Api.Services.Scraping.StoreScrapers;

/// <summary>
/// Walmart-specific scraper implementation.
/// Walmart uses PerimeterX anti-bot protection which blocks most automated requests.
/// This scraper uses a multi-strategy approach:
/// 1. Try Google Shopping (scrapes Walmart prices from Google's search results)
/// 2. Try Walmart's internal GraphQL API (used by the website itself)
/// 3. Try direct HTTP request (usually blocked by PerimeterX)
/// 4. Try category page
/// </summary>
public class WalmartScraper : BaseStoreScraper
{
    private readonly ScrapeLogger _scrapeLogger;
    private readonly GoogleShoppingScraper _googleShoppingScraper;

    public override string StoreName => "Walmart";

    protected override string SearchUrlTemplate =>
        "https://www.walmart.com/search?q={0}";

    // Walmart's internal GraphQL API endpoint
    private const string GraphQlApiUrl = "https://www.walmart.com/graphql";

    // Category IDs for Walmart's category pages
    private static readonly Dictionary<string, string> CategoryUrls = new()
    {
        ["Dairy & Eggs"] = "https://www.walmart.com/cp/dairy-eggs/1005863",
        ["Bakery & Bread"] = "https://www.walmart.com/cp/bakery-bread/1005864",
        ["Meat & Seafood"] = "https://www.walmart.com/cp/meat-seafood/1005865",
        ["Fruits & Vegetables"] = "https://www.walmart.com/cp/fruits-vegetables/1005862",
        ["Beverages"] = "https://www.walmart.com/cp/beverages/1005870",
        ["Pet Food"] = "https://www.walmart.com/cp/pet-supplies/1005869",
        ["Paper Products"] = "https://www.walmart.com/cp/paper-plastic/1005871",
        ["Medication & Health"] = "https://www.walmart.com/cp/otc-medications/1005868",
        ["Non-Food Items"] = "https://www.walmart.com/cp/household-essentials/1005872",
        ["Snacks & Pantry"] = "https://www.walmart.com/cp/snacks-candy/1005867"
    };

    public WalmartScraper(
        HttpClient httpClient,
        AppDbContext context,
        ILogger<WalmartScraper> logger,
        ScrapeLogger scrapeLogger)
        : base(httpClient, context, logger)
    {
        _scrapeLogger = scrapeLogger;
        _googleShoppingScraper = new GoogleShoppingScraper(httpClient, context,
            LoggerFactory.Create(b => b.AddConsole()).CreateLogger<GoogleShoppingScraper>(),
            scrapeLogger);
    }

    public override async Task<List<(string ProductName, decimal Price)>> ScrapeSearchTermAsync(
        string searchTerm, int categoryId, CancellationToken cancellationToken)
    {
        var results = new List<(string ProductName, decimal Price)>();

        try
        {
            // Strategy 1: Try Google Shopping (scrapes Walmart prices from Google)
            _scrapeLogger.Info(StoreName, "", $"Strategy 1: Trying Google Shopping for '{searchTerm}'...");
            results = await _googleShoppingScraper.ScrapeSearchTermAsync(searchTerm, categoryId, cancellationToken);

            if (results.Count > 0)
            {
                _scrapeLogger.Success(StoreName, "", $"Google Shopping found {results.Count} results for '{searchTerm}'");
                return results;
            }

            _scrapeLogger.Warn(StoreName, "", $"Google Shopping returned no results for '{searchTerm}'");

            // Strategy 2: Try Walmart's GraphQL API
            _scrapeLogger.Info(StoreName, "", $"Strategy 2: Trying GraphQL API for '{searchTerm}'...");
            results = await TryGraphQlApi(searchTerm, cancellationToken);

            if (results.Count > 0)
            {
                _scrapeLogger.Success(StoreName, "", $"GraphQL API found {results.Count} results for '{searchTerm}'");
                return results;
            }

            _scrapeLogger.Warn(StoreName, "", $"GraphQL API returned no results for '{searchTerm}'");

            // Strategy 3: Try direct HTTP request
            _scrapeLogger.Info(StoreName, "", $"Strategy 3: Direct HTTP search for '{searchTerm}'...");
            results = await TryDirectHttpSearch(searchTerm, cancellationToken);

            if (results.Count > 0)
            {
                _scrapeLogger.Success(StoreName, "", $"Direct HTTP found {results.Count} results for '{searchTerm}'");
                return results;
            }

            _scrapeLogger.Warn(StoreName, "", $"Direct HTTP blocked or no results for '{searchTerm}'");

            // Strategy 4: Try category page
            var categoryName = await GetCategoryName(categoryId);
            if (categoryName != null && CategoryUrls.TryGetValue(categoryName, out var categoryUrl))
            {
                _scrapeLogger.Info(StoreName, categoryName, $"Strategy 4: Trying category page...");
                results = await TryCategoryPage(categoryUrl, searchTerm, cancellationToken);
                if (results.Count > 0)
                {
                    _scrapeLogger.Success(StoreName, categoryName, $"Category page found {results.Count} results for '{searchTerm}'");
                    return results;
                }
                _scrapeLogger.Warn(StoreName, categoryName, $"Category page returned no results for '{searchTerm}'");
            }

            _scrapeLogger.Warn(StoreName, "", $"All 4 strategies failed for '{searchTerm}'. Walmart PerimeterX blocking all automated access.");
        }
        catch (Exception ex)
        {
            _scrapeLogger.Error(StoreName, "", $"Scrape error: {ex.Message}");
            Logger.LogError(ex, "Error scraping Walmart for '{SearchTerm}': {Message}", searchTerm, ex.Message);
        }

        return results;
    }

    /// <summary>
    /// Strategy 2: Try Walmart's internal GraphQL API.
    /// This is what the Walmart website uses internally to fetch product data.
    /// </summary>
    private async Task<List<(string, decimal)>> TryGraphQlApi(
        string searchTerm, CancellationToken cancellationToken)
    {
        var results = new List<(string, decimal)>();

        try
        {
            var query = new
            {
                query = @"
query search($query: String!) {
  search(query: $query, first: 10) {
    items {
      name
      price
      canonicalUrl
      image
    }
  }
}",
                variables = new { query = searchTerm }
            };

            var jsonContent = JsonSerializer.Serialize(query);
            var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Post, GraphQlApiUrl)
            {
                Content = content
            };

            request.Headers.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
                "(KHTML, like Gecko) Chrome/125.0.0.0 Safari/537.36");
            request.Headers.Accept.ParseAdd("*/*");
            request.Headers.AcceptLanguage.ParseAdd("en-US,en;q=0.9");
            request.Headers.Referrer = new Uri("https://www.walmart.com/");

            var response = await HttpClient.SendAsync(request, cancellationToken);
            var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode && !IsBlocked(responseText))
            {
                using var doc = JsonDocument.Parse(responseText);
                var root = doc.RootElement;

                if (root.TryGetProperty("data", out var data) &&
                    data.TryGetProperty("search", out var search) &&
                    search.TryGetProperty("items", out var items))
                {
                    foreach (var item in items.EnumerateArray())
                    {
                        var name = item.TryGetProperty("name", out var n) ? n.GetString() : null;
                        var price = item.TryGetProperty("price", out var p) ? p.GetDecimal() : 0m;

                        if (!string.IsNullOrWhiteSpace(name) && price > 0)
                        {
                            results.Add((name, price));
                        }
                    }
                }
            }
            else
            {
                _scrapeLogger.Debug(StoreName, "", $"GraphQL API blocked or error: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            _scrapeLogger.Debug(StoreName, "", $"GraphQL API error: {ex.Message}");
        }

        return results;
    }

    /// <summary>
    /// Strategy 3: Try direct HTTP request to Walmart search.
    /// </summary>
    private async Task<List<(string, decimal)>> TryDirectHttpSearch(
        string searchTerm, CancellationToken cancellationToken)
    {
        var results = new List<(string, decimal)>();
        var url = string.Format(SearchUrlTemplate, Uri.EscapeDataString(searchTerm));

        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        request.Headers.AcceptLanguage.ParseAdd("en-US,en;q=0.5");

        var response = await HttpClient.SendAsync(request, cancellationToken);
        var html = await response.Content.ReadAsStringAsync(cancellationToken);

        if (IsBlocked(html))
        {
            _scrapeLogger.Warn(StoreName, "", $"Direct HTTP blocked by PerimeterX for '{searchTerm}'");
            return results;
        }

        results = ParseProductsFromHtml(html);
        return results;
    }

    /// <summary>
    /// Strategy 4: Try category page.
    /// </summary>
    private async Task<List<(string, decimal)>> TryCategoryPage(
        string categoryUrl, string searchTerm, CancellationToken cancellationToken)
    {
        var results = new List<(string, decimal)>();

        var request = new HttpRequestMessage(HttpMethod.Get, categoryUrl);
        request.Headers.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        request.Headers.AcceptLanguage.ParseAdd("en-US,en;q=0.5");

        var response = await HttpClient.SendAsync(request, cancellationToken);
        var html = await response.Content.ReadAsStringAsync(cancellationToken);

        if (IsBlocked(html))
        {
            _scrapeLogger.Warn(StoreName, "", $"Category page blocked by PerimeterX");
            return results;
        }

        results = ParseProductsFromHtml(html);

        if (results.Count > 0)
        {
            results = results
                .Where(r => r.Item1.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                .Take(5)
                .ToList();
        }

        return results;
    }

    private bool IsBlocked(string html)
    {
        return html.Contains("Robot or human", StringComparison.OrdinalIgnoreCase) ||
               html.Contains("/blocked?", StringComparison.OrdinalIgnoreCase) ||
               (html.Contains("perimeterx", StringComparison.OrdinalIgnoreCase) &&
                html.Contains("blocked", StringComparison.OrdinalIgnoreCase));
    }

    private List<(string, decimal)> ParseProductsFromHtml(string html)
    {
        var results = new List<(string, decimal)>();

        try
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            // Try JSON-LD structured data
            var jsonLdNodes = doc.DocumentNode.SelectNodes(
                "//script[@type='application/ld+json']");
            if (jsonLdNodes != null)
            {
                foreach (var jsonNode in jsonLdNodes)
                {
                    var jsonText = jsonNode.InnerText?.Trim();
                    if (string.IsNullOrWhiteSpace(jsonText)) continue;

                    try
                    {
                        if (jsonText.Contains("\"ItemList\"") || jsonText.Contains("\"Product\""))
                        {
                            var productMatches = Regex.Matches(
                                jsonText, @"""name""\s*:\s*""([^""]+)""");
                            var priceMatches = Regex.Matches(
                                jsonText, @"""price""\s*:\s*""?([\d.]+)""?");

                            var count = Math.Min(productMatches.Count, priceMatches.Count);
                            for (int i = 0; i < Math.Min(count, 5); i++)
                            {
                                var name = productMatches[i].Groups[1].Value;
                                var priceText = priceMatches[i].Groups[1].Value;
                                var price = ParsePrice(priceText);
                                if (price > 0 && !string.IsNullOrWhiteSpace(name))
                                    results.Add((name, price));
                            }
                        }
                    }
                    catch { }
                }
            }

            // Try Redux state
            if (results.Count == 0)
            {
                var reduxMatch = Regex.Match(
                    html,
                    @"window\.__WML_REDUX_INITIAL_STATE__\s*=\s*({.*?});",
                    RegexOptions.Singleline);

                if (reduxMatch.Success)
                {
                    try
                    {
                        var reduxJson = reduxMatch.Groups[1].Value;
                        var nameMatches = Regex.Matches(
                            reduxJson, @"""name""\s*:\s*""([^""]+)""");
                        var priceMatches = Regex.Matches(
                            reduxJson, @"""price""\s*:\s*""?([\d.]+)""?");

                        var count = Math.Min(nameMatches.Count, priceMatches.Count);
                        for (int i = 0; i < Math.Min(count, 5); i++)
                        {
                            var name = nameMatches[i].Groups[1].Value;
                            var priceText = priceMatches[i].Groups[1].Value;
                            var price = ParsePrice(priceText);
                            if (price > 0 && !string.IsNullOrWhiteSpace(name))
                                results.Add((name, price));
                        }
                    }
                    catch { }
                }
            }

            // Try Next.js data
            if (results.Count == 0)
            {
                var nextDataMatch = Regex.Match(
                    html,
                    @"<script id=""__NEXT_DATA__""[^>]*type=""application/json""[^>]*>({.*?})</script>",
                    RegexOptions.Singleline);

                if (nextDataMatch.Success)
                {
                    try
                    {
                        var nextData = nextDataMatch.Groups[1].Value;
                        var nameMatches = Regex.Matches(
                            nextData, @"""name""\s*:\s*""([^""]+)""");
                        var priceMatches = Regex.Matches(
                            nextData, @"""price""\s*:\s*""?([\d.]+)""?");

                        var count = Math.Min(nameMatches.Count, priceMatches.Count);
                        for (int i = 0; i < Math.Min(count, 5); i++)
                        {
                            var name = nameMatches[i].Groups[1].Value;
                            var priceText = priceMatches[i].Groups[1].Value;
                            var price = ParsePrice(priceText);
                            if (price > 0 && !string.IsNullOrWhiteSpace(name))
                                results.Add((name, price));
                        }
                    }
                    catch { }
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Error parsing Walmart HTML");
        }

        return results;
    }

    private async Task<string?> GetCategoryName(int categoryId)
    {
        try
        {
            var category = await Context.Categories.FindAsync(categoryId);
            return category?.Name;
        }
        catch
        {
            return null;
        }
    }
}
