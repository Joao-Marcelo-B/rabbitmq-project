using RabbitMQProject.Models;

namespace RabbitMQProject.Services;

public interface INotificationService
{
    Task SendOrderCreatedNotificationAsync(Guid orderId, string customerName, string customerEmail, decimal totalAmount, CancellationToken cancellationToken = default);
    Task SendOrderStatusChangedNotificationAsync(Guid orderId, string customerEmail, OrderStatus newStatus, string? message = null, CancellationToken cancellationToken = default);
}
