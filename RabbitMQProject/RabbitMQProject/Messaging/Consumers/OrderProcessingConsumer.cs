using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQProject.Events;
using RabbitMQProject.Models;
using RabbitMQProject.Repositories;
using RabbitMQProject.Services;

namespace RabbitMQProject.Messaging.Consumers;

/// <summary>
/// Worker de Background que consome mensagens da fila de processamento de pedidos no RabbitMQ.
/// Responsável por processar pagamentos, validar estoque e atualizar o status do pedido.
/// </summary>
public class OrderProcessingConsumer : BackgroundService
{
    private readonly RabbitMqConnectionManager _connectionManager;
    private readonly RabbitMqConfiguration _config;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OrderProcessingConsumer> _logger;

    public OrderProcessingConsumer(
        RabbitMqConnectionManager connectionManager,
        IOptions<RabbitMqConfiguration> config,
        IServiceProvider serviceProvider,
        ILogger<OrderProcessingConsumer> logger)
    {
        _connectionManager = connectionManager;
        _config = config.Value;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("⏳ [OrderProcessingConsumer] Aguardando conexão para iniciar o consumo de mensagens...");

        try
        {
            var connection = await _connectionManager.GetConnectionAsync(stoppingToken);
            var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

            // 1. Garante que a Exchange existe
            await channel.ExchangeDeclareAsync(
                exchange: _config.ExchangeName,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                arguments: null,
                cancellationToken: stoppingToken
            );

            // 2. Garante que a Fila de Processamento existe
            // Dica de produção: arguments podem conter Dead Letter Exchange (x-dead-letter-exchange)
            var queueArgs = new Dictionary<string, object?>
            {
                { "x-dead-letter-exchange", _config.DeadLetterExchangeName },
                { "x-dead-letter-routing-key", "order.deadletter" }
            };

            await channel.QueueDeclareAsync(
                queue: _config.OrderProcessingQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null, // Pode substituir por queueArgs caso configure DLQ
                cancellationToken: stoppingToken
            );

            // 3. Faz o Bind entre a Fila e a Exchange através da Routing Key
            await channel.QueueBindAsync(
                queue: _config.OrderProcessingQueue,
                exchange: _config.ExchangeName,
                routingKey: _config.OrderRoutingKey,
                cancellationToken: stoppingToken
            );

            // 4. Configura Quality of Service (QoS / Prefetch): processa até 5 mensagens simultâneas por worker
            await channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: 5,
                global: false,
                cancellationToken: stoppingToken
            );

            _logger.LogInformation(
                "🎯 [OrderProcessingConsumer] Fila '{Queue}' conectada e escutando a Exchange '{Exchange}' com Routing Key '{Key}'.",
                _config.OrderProcessingQueue,
                _config.ExchangeName,
                _config.OrderRoutingKey
            );

            // 5. Configura o consumidor assíncrono
            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (sender, ea) =>
            {
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);
                var deliveryTag = ea.DeliveryTag;

                _logger.LogInformation("📥 [OrderProcessingConsumer] Mensagem recebida! Tag: {DeliveryTag}", deliveryTag);

                try
                {
                    var orderEvent = JsonSerializer.Deserialize<OrderCreatedEvent>(json);

                    if (orderEvent is not null)
                    {
                        using var scope = _serviceProvider.CreateScope();
                        var paymentService = scope.ServiceProvider.GetRequiredService<IPaymentService>();
                        var orderRepository = scope.ServiceProvider.GetRequiredService<IOrderRepository>();

                        _logger.LogInformation(
                            "⚙️ [OrderProcessingConsumer] Processando Pedido #{OrderId} do cliente {CustomerName} ({Amount:C})...",
                            orderEvent.OrderId,
                            orderEvent.CustomerName,
                            orderEvent.TotalAmount
                        );

                        // Atualiza status para 'Processing'
                        await orderRepository.UpdateStatusAsync(
                            orderEvent.OrderId,
                            OrderStatus.Processing,
                            "Processamento de pagamento iniciado pelo Worker"
                        );

                        // Processa pagamento
                        var paymentResult = await paymentService.ProcessPaymentAsync(
                            orderEvent.OrderId,
                            orderEvent.TotalAmount,
                            orderEvent.CustomerEmail,
                            stoppingToken
                        );

                        // Atualiza status para 'Approved' ou 'Rejected'
                        var finalStatus = paymentResult.IsSuccess ? OrderStatus.Approved : OrderStatus.Rejected;
                        await orderRepository.UpdateStatusAsync(
                            orderEvent.OrderId,
                            finalStatus,
                            paymentResult.Message
                        );

                        _logger.LogInformation("✅ [OrderProcessingConsumer] Pedido #{OrderId} finalizado com status '{Status}'.", orderEvent.OrderId, finalStatus);
                    }

                    // 6. Confirma o processamento com sucesso da mensagem (BasicAck)
                    await channel.BasicAckAsync(deliveryTag: deliveryTag, multiple: false, cancellationToken: stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ [OrderProcessingConsumer] Erro ao processar mensagem Tag: {DeliveryTag}.", deliveryTag);

                    // Rejeita a mensagem. Se requeue: false, ela vai para a Dead Letter Queue (se configurada)
                    await channel.BasicNackAsync(deliveryTag: deliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                }
            };

            // 7. Inicia o consumo na fila (autoAck: false para garantir confirmação manual)
            await channel.BasicConsumeAsync(
                queue: _config.OrderProcessingQueue,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken
            );

            // Mantém o BackgroundService em execução
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("🛑 [OrderProcessingConsumer] Worker finalizado.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [OrderProcessingConsumer] Erro crítico no worker.");
        }
    }
}
