namespace RabbitMQProject.Models;

public class OrderStatusHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public OrderStatus Status { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? Note { get; set; }

    public OrderStatusHistory() { }

    public OrderStatusHistory(OrderStatus status, DateTime timestamp, string? note = null)
    {
        Status = status;
        Timestamp = timestamp;
        Note = note;
    }
}
