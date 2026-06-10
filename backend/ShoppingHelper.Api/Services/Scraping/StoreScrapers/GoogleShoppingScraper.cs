using System.Text.Json;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using ShoppingHelper.Api.Data;

namespace ShoppingHelper.Api.Services.Scraping.StoreScrapers;

/// <summary>
/// Scrapes Walmart product prices from Bing Shopping search results.
/// Bing Shopping returns rich HTML with product cards that include
/// product name, price, and seller information. This approach avoids Walmart's
/// PerimeterX bot protection since we're querying Bing instead.
/// </summary>
public class GoogleShoppingScraper : BaseStoreScraper
{
    private readonly ScrapeLogger _scrapeLogger;

    public override string StoreName => "GoogleShopping";

    protected override string SearchUrlTemplate =>
        "https://www.bing.com/shop?q={0}+walmart";

    public GoogleShoppingScraper(
        HttpClient httpClient,
        AppDbContext context,
        ILogger<GoogleShoppingScraper> logger,
        ScrapeLogger scrapeLogger)
        : base(httpClient, context, logger)
    {
        _scrapeLogger = scrapeLogger;
    }

    public override async Task<List<(string ProductName, decimal Price)>> ScrapeSearchTermAsync(
        string searchTerm, int categoryId, CancellationToken cancellationToken)
    {
        var results = new List<(string ProductName, decimal Price)>();

        try
        {
            _scrapeLogger.Info(StoreName, "", $"Searching Bing Shopping for '{searchTerm}'...");

            var url = string.Format(SearchUrlTemplate, Uri.EscapeDataString(searchTerm));
            _scrapeLogger.Debug(StoreName, "", $"URL: {url}");

            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
                "(KHTML, like Gecko) Chrome/125.0.0.0 Safari/537.36");
            request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8");
            request.Headers.AcceptLanguage.ParseAdd("en-US,en;q=0.9");

            var response = await HttpClient.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken);
            var html = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _scrapeLogger.Warn(StoreName, "", $"Bing Shopping returned status {response.StatusCode}");
                return results;
            }

            _scrapeLogger.Debug(StoreName, "", $"HTML length: {html.Length} chars");

            // Parse Bing Shopping product cards
            results = ParseBingShoppingProducts(html);

            if (results.Count > 0)
            {
                _scrapeLogger.Success(StoreName, "", $"Found {results.Count} Walmart products via Bing Shopping for '{searchTerm}'");
                return results;
            }

            _scrapeLogger.Warn(StoreName, "", $"No Walmart products found on Bing Shopping for '{searchTerm}'");
        }
        catch (Exception ex)
        {
            _scrapeLogger.Error(StoreName, "", $"Bing Shopping error: {ex.Message}");
            Logger.LogError(ex, "Error scraping Bing Shopping for '{SearchTerm}': {Message}", searchTerm, ex.Message);
        }

        return results;
    }

    /// <summary>
    /// Parses Bing Shopping product cards from the HTML.
    /// Bing Shopping uses structured product cards with prices and seller info.
    /// </summary>
    private List<(string, decimal)> ParseBingShoppingProducts(string html)
    {
        var results = new List<(string, decimal)>();
        var seenProducts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            // Strategy 1: Find product items in the free offers grid
            // Bing Shopping uses li.br-item elements containing product info
            var productItems = doc.DocumentNode.SelectNodes(
                "//li[contains(@class, 'br-item')]") ??
                doc.DocumentNode.SelectNodes("//div[contains(@class, 'br-item')]");

            if (productItems != null)
            {
                _scrapeLogger.Debug(StoreName, "", $"Found {productItems.Count} product items");

                foreach (var item in productItems)
                {
                    try
                    {
                        // Check if this product is from Walmart by looking at seller name
                        var sellerNode = item.SelectSingleNode(
                            ".//div[contains(@class, 'br-sellerName')]") ??
                            item.SelectSingleNode(".//span[contains(@class, 'br-offSlrTxt')]") ??
                            item.SelectSingleNode(".//div[contains(@class, 'br-offSlr')]");

                        var sellerText = sellerNode?.InnerText?.Trim() ?? "";
                        bool isWalmart = sellerText.Contains("Walmart", StringComparison.OrdinalIgnoreCase);

                        // Also check links for walmart.com
                        if (!isWalmart)
                        {
                            var links = item.SelectNodes(".//a[contains(@href, 'walmart.com')]");
                            isWalmart = links != null && links.Count > 0;
                        }

                        if (!isWalmart)
                            continue;

                        // Extract product name from the title span or link
                        var nameNode = item.SelectSingleNode(
                            ".//div[contains(@class, 'br-title')]/span") ??
                            item.SelectSingleNode(".//div[contains(@class, 'br-title')]") ??
                            item.SelectSingleNode(".//span[contains(@class, 'br-offTtl')]") ??
                            item.SelectSingleNode(".//div[contains(@class, 'br-offTtl')]") ??
                            item.SelectSingleNode(".//a[contains(@class, 'br-titlelink')]");

                        var name = nameNode?.InnerText?.Trim();
                        if (string.IsNullOrWhiteSpace(name))
                        {
                            // Try getting from title attribute
                            name = nameNode?.GetAttributeValue("title", "")?.Trim();
                        }

                        if (string.IsNullOrWhiteSpace(name))
                            continue;

                        // Clean up the name
                        name = HtmlEntity.DeEntitize(name);
                        name = Regex.Replace(name, @"\s+", " ").Trim();

                        // Extract price
                        var priceNode = item.SelectSingleNode(
                            ".//div[contains(@class, 'br-price')]") ??
                            item.SelectSingleNode(".//span[contains(@class, 'br-price')]") ??
                            item.SelectSingleNode(".//div[contains(@class, 'pd-price')]") ??
                            item.SelectSingleNode(".//*[contains(@class, 'price')]");

                        var priceText = priceNode?.InnerText?.Trim();
                        var price = ParsePrice(priceText);

                        if (price > 0 && !string.IsNullOrWhiteSpace(name))
                        {
                            // Deduplicate by product name
                            var key = name.ToLowerInvariant().Trim();
                            if (seenProducts.Add(key))
                            {
                                results.Add((name, price));
                            }
                        }
                    }
                    catch { }
                }
            }

            // Strategy 2: Fallback - search for any Walmart links with prices in the page
            if (results.Count == 0)
            {
                _scrapeLogger.Debug(StoreName, "", "Trying fallback HTML parsing...");
                results = ParseWalmartLinksWithPrices(html, seenProducts);
            }
        }
        catch (Exception ex)
        {
            _scrapeLogger.Debug(StoreName, "", $"Bing Shopping parsing error: {ex.Message}");
        }

        return results;
    }

    /// <summary>
    /// Fallback: Find any links to walmart.com and try to extract product info.
    /// </summary>
    private List<(string, decimal)> ParseWalmartLinksWithPrices(string html, HashSet<string> seenProducts)
    {
        var results = new List<(string, decimal)>();

        try
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            // Find all links to walmart.com
            var walmartLinks = doc.DocumentNode.SelectNodes(
                "//a[contains(@href, 'walmart.com')]");

            if (walmartLinks == null)
                return results;

            foreach (var link in walmartLinks)
            {
                try
                {
                    // Walk up to find a container with price info
                    var container = link.Ancestors()
                        .FirstOrDefault(n => n.SelectSingleNode(".//*[contains(@class, 'price')]") != null ||
                                             n.SelectSingleNode(".//*[contains(@class, 'br-price')]") != null);

                    if (container == null)
                        container = link.ParentNode;

                    // Get product name from the link or nearby heading
                    var name = link.InnerText?.Trim();
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        var heading = container.SelectSingleNode(".//h2") ??
                                      container.SelectSingleNode(".//h3");
                        name = heading?.InnerText?.Trim();
                    }

                    if (string.IsNullOrWhiteSpace(name))
                        continue;

                    name = HtmlEntity.DeEntitize(name);
                    name = Regex.Replace(name, @"\s+", " ").Trim();

                    // Get price
                    var priceNode = container.SelectSingleNode(
                        ".//span[contains(@class, 'br-price')]") ??
                        container.SelectSingleNode(".//span[contains(@class, 'price')]") ??
                        container.SelectSingleNode(".//*[contains(@aria-label, 'price')]");

                    var priceText = priceNode?.InnerText?.Trim();
                    var price = ParsePrice(priceText);

                    if (price > 0)
                    {
                        var key = name.ToLowerInvariant().Trim();
                        if (seenProducts.Add(key))
                        {
                            results.Add((name, price));
                        }
                    }
                }
                catch { }
            }
        }
        catch (Exception ex)
        {
            _scrapeLogger.Debug(StoreName, "", $"Fallback parsing error: {ex.Message}");
        }

        return results;
    }
}
