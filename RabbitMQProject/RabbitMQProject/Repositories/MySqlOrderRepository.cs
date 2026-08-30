using Microsoft.EntityFrameworkCore;
using RabbitMQProject.Data;
using RabbitMQProject.Models;

namespace RabbitMQProject.Repositories;

public class MySqlOrderRepository : IOrderRepository
{
    private readonly AppDbContext _context;
    private readonly ILogger<MySqlOrderRepository> _logger;

    public MySqlOrderRepository(AppDbContext context, ILogger<MySqlOrderRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Order?> GetByIdAsync(Guid id)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task<IEnumerable<Order>> GetAllAsync()
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();
    }

    public async Task<Order> CreateAsync(Order order)
    {
        order.RecalculateTotal();
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        _logger.LogInformation("💾 [MySQL] Pedido #{OrderId} salvo com sucesso no banco de dados!", order.Id);
        return order;
    }

    public async Task<bool> UpdateStatusAsync(Guid id, OrderStatus newStatus, string? note = null)
    {
        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
        {
            _logger.LogWarning("⚠️ [MySQL] Tentativa de atualizar status de pedido inexistente #{OrderId}.", id);
            return false;
        }

        order.Status = newStatus;
        order.UpdatedAt = DateTime.UtcNow;

        var historyEntry = new OrderStatusHistory
        {
            Id = Guid.NewGuid(),
            OrderId = id,
            Status = newStatus,
            Timestamp = DateTime.UtcNow,
            Note = note
        };

        _context.OrderStatusHistories.Add(historyEntry);
        await _context.SaveChangesAsync();

        _logger.LogInformation("🔄 [MySQL] Status do pedido #{OrderId} atualizado para '{Status}' no banco de dados.", id, newStatus);
        return true;
    }
}
