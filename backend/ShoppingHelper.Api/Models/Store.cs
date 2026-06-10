using System.ComponentModel.DataAnnotations;

namespace ShoppingHelper.Api.Models;

public class Store
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? LogoUrl { get; set; }

    [MaxLength(200)]
    public string? WebsiteUrl { get; set; }

    public ICollection<Price> Prices { get; set; } = new List<Price>();
}
