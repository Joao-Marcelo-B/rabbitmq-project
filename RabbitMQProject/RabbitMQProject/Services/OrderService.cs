using Microsoft.Extensions.Options;
using RabbitMQProject.DTOs;
using RabbitMQProject.Events;
using RabbitMQProject.Messaging;
using RabbitMQProject.Models;
using RabbitMQProject.Repositories;

namespace RabbitMQProject.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _repository;
    private readonly IMessagePublisher _publisher;
    private readonly IPaymentService _paymentService;
    private readonly INotificationService _notificationService;
    private readonly RabbitMqConfiguration _rabbitConfig;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IOrderRepository repository,
        IMessagePublisher publisher,
        IPaymentService paymentService,
        INotificationService notificationService,
        IOptions<RabbitMqConfiguration> rabbitConfig,
        ILogger<OrderService> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _paymentService = paymentService;
        _notificationService = notificationService;
        _rabbitConfig = rabbitConfig.Value;
        _logger = logger;
    }

    public async Task<OrderResponseDto> CreateOrderAsync(CreateOrderDto request, CancellationToken cancellationToken = default)
    {
        // 1. Cria a entidade Order a partir do DTO
        var order = new Order
        {
            Customer = new Customer(
                Guid.NewGuid(),
                request.CustomerName,
                request.CustomerEmail,
                request.CustomerPhone
            ),
            Items = request.Items.Select(i => new OrderItem(
                i.ProductId,
                i.ProductName,
                i.Quantity,
                i.UnitPrice
            )).ToList(),
            Status = OrderStatus.Pending
        };

        order.StatusHistory.Add(new OrderStatusHistory(
            OrderStatus.Pending,
            DateTime.UtcNow,
            "Pedido criado via API e registrado como Pendente."
        ));

        // 2. Salva o pedido no repositório de dados
        await _repository.CreateAsync(order);
        _logger.LogInformation("📦 [API] Pedido #{OrderId} salvo com status {Status}.", order.Id, order.Status);

        // 3. Monta o evento OrderCreatedEvent para enviar ao Message Broker
        var orderCreatedEvent = new OrderCreatedEvent(
            order.Id,
            order.Customer.Id,
            order.Customer.Name,
            order.Customer.Email,
            order.TotalAmount,
            order.Items.Count,
            order.CreatedAt
        );

        // 4. Publica o evento assincronamente no RabbitMQ (ou fallback in-memory)
        await _publisher.PublishAsync(
            exchange: _rabbitConfig.ExchangeName,
            routingKey: _rabbitConfig.OrderRoutingKey,
            message: orderCreatedEvent,
            cancellationToken: cancellationToken
        );

        _logger.LogInformation("⚡ [API] Pedido #{OrderId} despachado para a fila assíncrona com sucesso!", order.Id);

        // 5. Retorna imediatamente a resposta com status Pending (tempo de resposta ultra-rápido)
        return OrderResponseDto.FromOrder(order);
    }

    public async Task<OrderResponseDto?> GetOrderByIdAsync(Guid id)
    {
        var order = await _repository.GetByIdAsync(id);
        return order is not null ? OrderResponseDto.FromOrder(order) : null;
    }

    public async Task<IEnumerable<OrderResponseDto>> GetAllOrdersAsync()
    {
        var orders = await _repository.GetAllAsync();
        return orders.Select(OrderResponseDto.FromOrder);
    }

    /// <summary>
    /// Demonstração do fluxo síncrono/monolítico SEM mensageria.
    /// Bloqueia a requisição HTTP por ~3.5 segundos executando tudo em sequência.
    /// </summary>
    public async Task<OrderResponseDto> SimulateSynchronousProcessingAsync(CreateOrderDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("⚠️ [Modo Síncrono] Iniciando processamento bloqueante (sem RabbitMQ)...");

        var order = new Order
        {
            Customer = new Customer(
                Guid.NewGuid(),
                request.CustomerName,
                request.CustomerEmail,
                request.CustomerPhone
            ),
            Items = request.Items.Select(i => new OrderItem(
                i.ProductId,
                i.ProductName,
                i.Quantity,
                i.UnitPrice
            )).ToList(),
            Status = OrderStatus.Pending
        };

        order.StatusHistory.Add(new OrderStatusHistory(OrderStatus.Pending, DateTime.UtcNow, "Pedido criado (Modo Síncrono)"));
        await _repository.CreateAsync(order);

        // 1. Bloqueia enviando e-mail
        await _notificationService.SendOrderCreatedNotificationAsync(
            order.Id,
            order.Customer.Name,
            order.Customer.Email,
            order.TotalAmount,
            cancellationToken
        );

        // 2. Bloqueia processando pagamento
        var paymentResult = await _paymentService.ProcessPaymentAsync(
            order.Id,
            order.TotalAmount,
            order.Customer.Email,
            cancellationToken
        );

        var finalStatus = paymentResult.IsSuccess ? OrderStatus.Approved : OrderStatus.Rejected;
        await _repository.UpdateStatusAsync(order.Id, finalStatus, paymentResult.Message);

        _logger.LogInformation("✅ [Modo Síncrono] Processamento finalizado após bloquear a requisição HTTP.");

        var updatedOrder = await _repository.GetByIdAsync(order.Id);
        return OrderResponseDto.FromOrder(updatedOrder ?? order);
    }
}
