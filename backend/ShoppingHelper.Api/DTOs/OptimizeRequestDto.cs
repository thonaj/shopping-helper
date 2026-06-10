using System.ComponentModel.DataAnnotations;

namespace ShoppingHelper.Api.DTOs;

public class OptimizeRequestDto
{
    [Required]
    [MinLength(1)]
    public List<int> StoreIds { get; set; } = new();

    [Required]
    [MinLength(1)]
    public List<string> Items { get; set; } = new();
}
