namespace ShoppingHelper.Api.DTOs;

public class ProductSearchResultDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal? LowestPrice { get; set; }
    public string? StoreName { get; set; }
    public int Score { get; set; }
}
