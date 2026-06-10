namespace ShoppingHelper.Api.Models;

public class Price
{
    public int Id { get; set; }

    public int StoreId { get; set; }
    public Store Store { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public decimal Amount { get; set; }

    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}
