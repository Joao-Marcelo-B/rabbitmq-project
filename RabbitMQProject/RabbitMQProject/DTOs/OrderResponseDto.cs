using RabbitMQProject.Models;

namespace RabbitMQProject.DTOs;

public record OrderItemResponseDto(
    string ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice
);

public record OrderStatusHistoryDto(
    string Status,
    DateTime Timestamp,
    string? Note
);

public record OrderResponseDto(
    Guid Id,
    string CustomerName,
    string CustomerEmail,
    string CustomerPhone,
    decimal TotalAmount,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    List<OrderItemResponseDto> Items,
    List<OrderStatusHistoryDto> History
)
{
    public static OrderResponseDto FromOrder(Order order)
    {
        return new OrderResponseDto(
            order.Id,
            order.Customer.Name,
            order.Customer.Email,
            order.Customer.Phone,
            order.TotalAmount,
            order.Status.ToString(),
            order.CreatedAt,
            order.UpdatedAt,
            order.Items.Select(i => new OrderItemResponseDto(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.TotalPrice)).ToList(),
            order.StatusHistory.Select(h => new OrderStatusHistoryDto(h.Status.ToString(), h.Timestamp, h.Note)).ToList()
        );
    }
}
