using RabbitMQProject.Models;

namespace RabbitMQProject.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id);
    Task<IEnumerable<Order>> GetAllAsync();
    Task<Order> CreateAsync(Order order);
    Task<bool> UpdateStatusAsync(Guid id, OrderStatus newStatus, string? note = null);
}
