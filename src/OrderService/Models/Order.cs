using System.ComponentModel.DataAnnotations;

namespace OrderService.Models;

public class Order
{
    public string TransactionId { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class CreateOrderRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string TransactionId { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^4251-R[1-3]$")]
    public string ResourceId { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

public class UpdateOrderRequest
{
    [Required]
    [RegularExpression(@"^4251-R[1-3]$")]
    public string ResourceId { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}
