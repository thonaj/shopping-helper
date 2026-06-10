using System.ComponentModel.DataAnnotations;

namespace ShoppingHelper.Api.Models;

public class Category
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
