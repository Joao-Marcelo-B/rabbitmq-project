using System.Text.Json;
using RabbitMQProject.Events;
using RabbitMQProject.Repositories;
using RabbitMQProject.Services;

namespace RabbitMQProject.Messaging;

/// <summary>
/// Publicador em memória (Fallback / Simulação Local).
/// Utilizado quando o RabbitMQ ainda não estiver ativo ou configurado.
/// </summary>
public class InMemoryMessagePublisher : IMessagePublisher
{
    private readonly ILogger<InMemoryMessagePublisher> _logger;
    private readonly IServiceProvider _serviceProvider;

    public InMemoryMessagePublisher(ILogger<InMemoryMessagePublisher> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    public async Task PublishAsync<T>(string exchange, string routingKey, T message, CancellationToken cancellationToken = default) where T : class
    {
        _logger.LogWarning(
            "⚠️ [InMemoryPublisher] Publicando mensagem em memória (RabbitMQ desativado nas configurações)." +
            "\nExchange: {Exchange} | RoutingKey: {RoutingKey} | Payload: {Payload}",
            exchange,
            routingKey,
            JsonSerializer.Serialize(message)
        );

        // Se for OrderCreatedEvent, executa o processamento em background (fire and forget assíncrono simulado)
        if (message is OrderCreatedEvent orderCreated)
        {
            _ = Task.Run(async () =>
            {
                using var scope = _serviceProvider.CreateScope();
                var paymentService = scope.ServiceProvider.GetRequiredService<IPaymentService>();
                var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                var orderRepo = scope.ServiceProvider.GetRequiredService<IOrderRepository>();

                // 1. Notifica cliente
                await notificationService.SendOrderCreatedNotificationAsync(
                    orderCreated.OrderId,
                    orderCreated.CustomerName,
                    orderCreated.CustomerEmail,
                    orderCreated.TotalAmount
                );

                // 2. Processa pagamento
                var paymentResult = await paymentService.ProcessPaymentAsync(
                    orderCreated.OrderId,
                    orderCreated.TotalAmount,
                    orderCreated.CustomerEmail
                );

                // 3. Atualiza status no repositório
                var newStatus = paymentResult.IsSuccess ? Models.OrderStatus.Approved : Models.OrderStatus.Rejected;
                await orderRepo.UpdateStatusAsync(orderCreated.OrderId, newStatus, paymentResult.Message);

                // 4. Notifica status final
                await notificationService.SendOrderStatusChangedNotificationAsync(
                    orderCreated.OrderId,
                    orderCreated.CustomerEmail,
                    newStatus,
                    paymentResult.Message
                );
            });
        }

        await Task.CompletedTask;
    }
}
