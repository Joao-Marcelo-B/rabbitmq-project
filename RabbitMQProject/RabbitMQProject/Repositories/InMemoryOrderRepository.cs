using System.Collections.Concurrent;
using RabbitMQProject.Models;

namespace RabbitMQProject.Repositories;

public class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public InMemoryOrderRepository()
    {
        // Adiciona um pedido de exemplo para facilitar os testes iniciais
        var sampleOrder = new Order
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Customer = new Customer(
                Guid.NewGuid(),
                "Maria Silva",
                "maria.silva@exemplo.com",
                "+55 11 98888-7777"
            ),
            Items = new List<OrderItem>
            {
                new("PROD-001", "Teclado Mecânico RGB", 1, 350.00m),
                new("PROD-002", "Mouse Gamer 16000 DPI", 1, 150.00m)
            },
            Status = OrderStatus.Approved,
            CreatedAt = DateTime.UtcNow.AddHours(-2)
        };
        sampleOrder.StatusHistory.Add(new OrderStatusHistory(OrderStatus.Pending, DateTime.UtcNow.AddHours(-2), "Pedido criado via API"));
        sampleOrder.StatusHistory.Add(new OrderStatusHistory(OrderStatus.Approved, DateTime.UtcNow.AddHours(-2).AddSeconds(5), "Pagamento aprovado"));

        _orders.TryAdd(sampleOrder.Id, sampleOrder);
    }

    public Task<Order?> GetByIdAsync(Guid id)
    {
        _orders.TryGetValue(id, out var order);
        return Task.FromResult(order);
    }

    public Task<IEnumerable<Order>> GetAllAsync()
    {
        return Task.FromResult<IEnumerable<Order>>(_orders.Values.OrderByDescending(o => o.CreatedAt));
    }

    public Task<Order> CreateAsync(Order order)
    {
        _orders.TryAdd(order.Id, order);
        return Task.FromResult(order);
    }

    public Task<bool> UpdateStatusAsync(Guid id, OrderStatus newStatus, string? note = null)
    {
        if (_orders.TryGetValue(id, out var order))
        {
            lock (order)
            {
                order.UpdateStatus(newStatus, note);
            }
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }
}
