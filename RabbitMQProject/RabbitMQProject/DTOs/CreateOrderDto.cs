namespace RabbitMQProject.DTOs;

public record CreateOrderItemDto(
    string ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice
);

public record CreateOrderDto(
    string CustomerName,
    string CustomerEmail,
    string CustomerPhone,
    List<CreateOrderItemDto> Items
);
