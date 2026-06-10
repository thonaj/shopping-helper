namespace ShoppingHelper.Api.DTOs;

public class ScrapeRequestDto
{
    /// <summary>
    /// Store IDs to scrape. If empty, scrape all stores.
    /// </summary>
    public List<int> StoreIds { get; set; } = new();

    /// <summary>
    /// Category IDs to scrape. If empty, scrape all enabled categories.
    /// </summary>
    public List<int> CategoryIds { get; set; } = new();

    /// <summary>
    /// "full" = rescrape everything, "incremental" = only new items
    /// </summary>
    public string Mode { get; set; } = "incremental";
}

public class ScrapeStatusDto
{
    public bool IsRunning { get; set; }
    public DateTime? LastScrapeTime { get; set; }
    public int TotalProductsFound { get; set; }
    public List<StoreScrapeStatusDto> StoreStatuses { get; set; } = new();
}

public class StoreScrapeStatusDto
{
    public int StoreId { get; set; }
    public string StoreName { get; set; } = string.Empty;
    public DateTime? LastScrapeTime { get; set; }
    public int ProductsFound { get; set; }
    public string? Error { get; set; }
}
