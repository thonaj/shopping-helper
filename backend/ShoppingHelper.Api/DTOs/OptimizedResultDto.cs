namespace ShoppingHelper.Api.DTOs;

public class OptimizedResultDto
{
    public List<StoreResultDto> StoreResults { get; set; } = new();
    public decimal GrandTotal { get; set; }
}

public class StoreResultDto
{
    public int StoreId { get; set; }
    public string StoreName { get; set; } = string.Empty;
    public List<ItemResultDto> Items { get; set; } = new();
    public decimal Total { get; set; }
}

public class ItemResultDto
{
    public string ItemName { get; set; } = string.Empty;
    public string MatchedProductName { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
