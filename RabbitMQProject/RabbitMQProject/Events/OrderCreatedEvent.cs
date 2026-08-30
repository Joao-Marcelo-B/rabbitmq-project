namespace RabbitMQProject.Events;

/// <summary>
/// Evento disparado quando um novo pedido é registrado na API.
/// Este evento será publicado na exchange do RabbitMQ para processamento assíncrono.
/// </summary>
public record OrderCreatedEvent(
    Guid OrderId,
    Guid CustomerId,
    string CustomerName,
    string CustomerEmail,
    decimal TotalAmount,
    int ItemsCount,
    DateTime CreatedAt
);
