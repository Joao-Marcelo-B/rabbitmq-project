using RabbitMQProject.Models;

namespace RabbitMQProject.Events;

/// <summary>
/// Evento disparado após o consumidor processar o pedido (pagamento/estoque).
/// </summary>
public record OrderProcessedEvent(
    Guid OrderId,
    OrderStatus Status,
    decimal TotalAmount,
    string? Notes,
    DateTime ProcessedAt
);
