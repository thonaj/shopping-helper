using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ShoppingHelper.Api.DTOs;
using ShoppingHelper.Api.Services.Scraping;

namespace ShoppingHelper.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScraperController : ControllerBase
{
    private readonly IScraperService _scraperService;

    public ScraperController(IScraperService scraperService)
    {
        _scraperService = scraperService;
    }

    /// <summary>
    /// POST /api/scraper/start
    /// Starts a scraping job for the specified stores and categories.
    /// </summary>
    [HttpPost("start")]
    public async Task<ActionResult<ScrapeStatusDto>> StartScrape([FromBody] ScrapeRequestDto request)
    {
        var status = await _scraperService.StartScrapeAsync(request);
        return Ok(status);
    }

    /// <summary>
    /// GET /api/scraper/status
    /// Returns the current status of the scraper.
    /// </summary>
    [HttpGet("status")]
    public async Task<ActionResult<ScrapeStatusDto>> GetStatus()
    {
        var status = await _scraperService.GetStatusAsync();
        return Ok(status);
    }

    /// <summary>
    /// GET /api/scraper/logs
    /// Returns recent scrape logs.
    /// </summary>
    [HttpGet("logs")]
    public ActionResult<List<ScrapeLogEntry>> GetLogs([FromQuery] int count = 200)
    {
        var logs = _scraperService.GetLogger().GetRecentLogs(count);
        return Ok(logs);
    }

    /// <summary>
    /// GET /api/scraper/logs/stream
    /// Server-Sent Events endpoint that streams scrape logs in real-time.
    /// </summary>
    [HttpGet("logs/stream")]
    public async Task StreamLogs(CancellationToken cancellationToken)
    {
        Response.Headers["Content-Type"] = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["Connection"] = "keep-alive";
        Response.Headers["X-Accel-Buffering"] = "no";

        var logger = _scraperService.GetLogger();
        var lastCount = logger.GetRecentLogs().Count;

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var logs = logger.GetRecentLogs();
                if (logs.Count > lastCount)
                {
                    // Send only new logs
                    var newLogs = logs.Skip(lastCount).ToList();
                    lastCount = logs.Count;

                    var json = JsonSerializer.Serialize(newLogs);
                    await Response.WriteAsync($"data: {json}\n\n", cancellationToken);
                    await Response.Body.FlushAsync(cancellationToken);
                }

                // Also send status updates
                var status = await _scraperService.GetStatusAsync();
                var statusJson = JsonSerializer.Serialize(status);
                await Response.WriteAsync($"event: status\ndata: {statusJson}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);

                await Task.Delay(1000, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Client disconnected, that's fine
        }
    }

    /// <summary>
    /// GET /api/scraper/logs/file
    /// Returns the full content of the current log file.
    /// </summary>
    [HttpGet("logs/file")]
    public ActionResult GetLogFile()
    {
        var content = _scraperService.GetLogger().ReadLogFile();
        return Ok(new { content, logDirectory = _scraperService.GetLogger().GetLogDirectory() });
    }

    /// <summary>
    /// GET /api/scraper/debug/googleshopping?search=milk
    /// Debug endpoint that fetches Bing Shopping results for a Walmart product search
    /// and returns the parsed data for analysis.
    /// Bing Shopping is used as a proxy to find Walmart products without triggering
    /// Walmart's PerimeterX bot protection.
    /// </summary>
    [HttpGet("debug/googleshopping")]
    public async Task<ActionResult> DebugGoogleShopping([FromQuery] string search = "milk")
    {
        var httpClientFactory = HttpContext.RequestServices.GetRequiredService<IHttpClientFactory>();
        var httpClient = httpClientFactory.CreateClient("ScraperClient");
        var loggerFactory = HttpContext.RequestServices.GetRequiredService<ILoggerFactory>();
        var context = HttpContext.RequestServices.GetRequiredService<Data.AppDbContext>();

        var scrapeLogger = _scraperService.GetLogger();
        var googleScraper = new Services.Scraping.StoreScrapers.GoogleShoppingScraper(
            httpClient, context, loggerFactory.CreateLogger<Services.Scraping.StoreScrapers.GoogleShoppingScraper>(), scrapeLogger);

        var results = new Dictionary<string, object>();

        // Test the Bing Shopping search (same URL the scraper uses)
        var searchUrl = $"https://www.bing.com/shop?q={Uri.EscapeDataString(search)}+walmart";
        var request = new HttpRequestMessage(HttpMethod.Get, searchUrl);
        request.Headers.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/125.0.0.0 Safari/537.36");
        request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8");
        request.Headers.AcceptLanguage.ParseAdd("en-US,en;q=0.9");

        var response = await httpClient.SendAsync(request);
        var html = await response.Content.ReadAsStringAsync();

        // Save HTML for analysis
        var debugDir = Path.Combine(Path.GetTempPath(), "ShoppingHelper", "debug");
        Directory.CreateDirectory(debugDir);
        var htmlFile = Path.Combine(debugDir, $"googleshopping-{search}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.html");
        await System.IO.File.WriteAllTextAsync(htmlFile, html);

        results["search_url"] = searchUrl;
        results["status_code"] = (int)response.StatusCode;
        results["html_length"] = html.Length;
        results["html_saved_to"] = htmlFile;
        results["html_preview"] = html.Length > 3000 ? html[..3000] : html;

        // Check for key data patterns
        results["has_json_ld"] = html.Contains("\"application/ld+json\"");
        results["has_product_schema"] = html.Contains("\"Product\"", StringComparison.OrdinalIgnoreCase);
        results["has_walmart_link"] = html.Contains("walmart.com", StringComparison.OrdinalIgnoreCase);
        results["has_price"] = html.Contains("\"price\"", StringComparison.OrdinalIgnoreCase);
        results["has_offer"] = html.Contains("\"Offer\"", StringComparison.OrdinalIgnoreCase);
        results["has_item_list"] = html.Contains("\"ItemList\"", StringComparison.OrdinalIgnoreCase);
        results["has_bing_product_cards"] = html.Contains("br-item") || html.Contains("br-title") || html.Contains("br-price");

        // Try parsing with the scraper
        var parsedResults = await googleScraper.ScrapeSearchTermAsync(search, 0, CancellationToken.None);
        results["parsed_products"] = parsedResults.Select(r => new { name = r.ProductName, price = r.Price }).ToList();
        results["parsed_count"] = parsedResults.Count;

        return Ok(results);
    }

    /// <summary>
    /// GET /api/scraper/debug/walmart?search=milk
    /// Debug endpoint that fetches a Walmart page and saves the raw HTML for analysis.
    /// </summary>
    [HttpGet("debug/walmart")]
    public async Task<ActionResult> DebugWalmart([FromQuery] string search = "milk")
    {
        var httpClientFactory = HttpContext.RequestServices.GetRequiredService<IHttpClientFactory>();
        var httpClient = httpClientFactory.CreateClient("ScraperClient");

        var results = new Dictionary<string, object>();

        // Test 1: Search page
        var searchUrl = $"https://www.walmart.com/search?q={Uri.EscapeDataString(search)}";
        var searchRequest = new HttpRequestMessage(HttpMethod.Get, searchUrl);
        searchRequest.Headers.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        searchRequest.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        searchRequest.Headers.AcceptLanguage.ParseAdd("en-US,en;q=0.5");

        var searchResponse = await httpClient.SendAsync(searchRequest);
        var searchHtml = await searchResponse.Content.ReadAsStringAsync();

        var searchBlocked = searchHtml.Contains("Robot or human", StringComparison.OrdinalIgnoreCase) ||
                            searchHtml.Contains("/blocked?", StringComparison.OrdinalIgnoreCase) ||
                            (searchHtml.Contains("perimeterx", StringComparison.OrdinalIgnoreCase));

        // Save search HTML for analysis
        var debugDir = Path.Combine(Path.GetTempPath(), "ShoppingHelper", "debug");
        Directory.CreateDirectory(debugDir);
        var searchFile = Path.Combine(debugDir, $"walmart-search-{search}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.html");
        await System.IO.File.WriteAllTextAsync(searchFile, searchHtml);

        results["search_url"] = searchUrl;
        results["search_status_code"] = (int)searchResponse.StatusCode;
        results["search_blocked"] = searchBlocked;
        results["search_html_length"] = searchHtml.Length;
        results["search_html_saved_to"] = searchFile;
        results["search_html_preview"] = searchHtml.Length > 2000 ? searchHtml[..2000] : searchHtml;

        // Test 2: Category page
        var categoryUrl = "https://www.walmart.com/cp/dairy-eggs/1005863";
        var categoryRequest = new HttpRequestMessage(HttpMethod.Get, categoryUrl);
        categoryRequest.Headers.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        categoryRequest.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        categoryRequest.Headers.AcceptLanguage.ParseAdd("en-US,en;q=0.5");

        var categoryResponse = await httpClient.SendAsync(categoryRequest);
        var categoryHtml = await categoryResponse.Content.ReadAsStringAsync();

        var categoryBlocked = categoryHtml.Contains("Robot or human", StringComparison.OrdinalIgnoreCase) ||
                              categoryHtml.Contains("/blocked?", StringComparison.OrdinalIgnoreCase) ||
                              (categoryHtml.Contains("perimeterx", StringComparison.OrdinalIgnoreCase));

        var categoryFile = Path.Combine(debugDir, $"walmart-category-dairy-{DateTime.UtcNow:yyyyMMdd-HHmmss}.html");
        await System.IO.File.WriteAllTextAsync(categoryFile, categoryHtml);

        results["category_url"] = categoryUrl;
        results["category_status_code"] = (int)categoryResponse.StatusCode;
        results["category_blocked"] = categoryBlocked;
        results["category_html_length"] = categoryHtml.Length;
        results["category_html_saved_to"] = categoryFile;
        results["category_html_preview"] = categoryHtml.Length > 2000 ? categoryHtml[..2000] : categoryHtml;

        // Check for key data patterns
        results["search_has_json_ld"] = searchHtml.Contains("\"application/ld+json\"");
        results["search_has_redux_state"] = searchHtml.Contains("__WML_REDUX_INITIAL_STATE__");
        results["search_has_next_data"] = searchHtml.Contains("__NEXT_DATA__");
        results["search_has_product_data"] = searchHtml.Contains("\"product\"", StringComparison.OrdinalIgnoreCase);
        results["search_has_item_list"] = searchHtml.Contains("\"ItemList\"");
        results["search_has_price"] = searchHtml.Contains("\"price\"", StringComparison.OrdinalIgnoreCase);

        results["category_has_json_ld"] = categoryHtml.Contains("\"application/ld+json\"");
        results["category_has_redux_state"] = categoryHtml.Contains("__WML_REDUX_INITIAL_STATE__");
        results["category_has_next_data"] = categoryHtml.Contains("__NEXT_DATA__");
        results["category_has_product_data"] = categoryHtml.Contains("\"product\"", StringComparison.OrdinalIgnoreCase);
        results["category_has_item_list"] = categoryHtml.Contains("\"ItemList\"");
        results["category_has_price"] = categoryHtml.Contains("\"price\"", StringComparison.OrdinalIgnoreCase);

        return Ok(results);
    }
}
