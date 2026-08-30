namespace RabbitMQProject.Models;

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Customer Customer { get; set; } = new();
    public List<OrderItem> Items { get; set; } = new();
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public List<OrderStatusHistory> StatusHistory { get; set; } = new();

    public void RecalculateTotal()
    {
        TotalAmount = Items.Sum(i => i.TotalPrice);
    }

    public void UpdateStatus(OrderStatus newStatus, string? note = null)
    {
        Status = newStatus;
        UpdatedAt = DateTime.UtcNow;
        StatusHistory.Add(new OrderStatusHistory(newStatus, DateTime.UtcNow, note) { OrderId = Id });
    }
}
