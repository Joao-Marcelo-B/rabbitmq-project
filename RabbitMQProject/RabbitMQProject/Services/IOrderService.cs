using RabbitMQProject.DTOs;

namespace RabbitMQProject.Services;

public interface IOrderService
{
    Task<OrderResponseDto> CreateOrderAsync(CreateOrderDto request, CancellationToken cancellationToken = default);
    Task<OrderResponseDto?> GetOrderByIdAsync(Guid id);
    Task<IEnumerable<OrderResponseDto>> GetAllOrdersAsync();
    Task<OrderResponseDto> SimulateSynchronousProcessingAsync(CreateOrderDto request, CancellationToken cancellationToken = default);
}
