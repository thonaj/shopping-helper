using ShoppingHelper.Api.DTOs;

namespace ShoppingHelper.Api.Services.Scraping;

public interface IScraperService
{
    /// <summary>
    /// Starts a scraping job asynchronously.
    /// </summary>
    Task<ScrapeStatusDto> StartScrapeAsync(ScrapeRequestDto request);

    /// <summary>
    /// Gets the current status of the scraper.
    /// </summary>
    Task<ScrapeStatusDto> GetStatusAsync();

    /// <summary>
    /// Gets the scrape logger for reading logs.
    /// </summary>
    ScrapeLogger GetLogger();
}
