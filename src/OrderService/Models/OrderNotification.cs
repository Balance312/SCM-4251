
namespace OrderService.Models;

public class OrderNotification
{
    public string EventType { get; set; } = string.Empty;
    public string TransactionId { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int RemainingCapacity { get; set; }
    public DateTime TimestampUtc { get; set; }
}
