using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQProject.Events;
using RabbitMQProject.Services;

namespace RabbitMQProject.Messaging.Consumers;

/// <summary>
/// Worker de Background que consome mensagens da fila de notificações no RabbitMQ.
/// Demonstra o padrão Publish/Subscribe: A mesma mensagem publicada na Exchange
/// é roteada em paralelo para a fila de pagamentos E para a fila de notificações.
/// </summary>
public class OrderNotificationConsumer : BackgroundService
{
    private readonly RabbitMqConnectionManager _connectionManager;
    private readonly RabbitMqConfiguration _config;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OrderNotificationConsumer> _logger;

    public OrderNotificationConsumer(
        RabbitMqConnectionManager connectionManager,
        IOptions<RabbitMqConfiguration> config,
        IServiceProvider serviceProvider,
        ILogger<OrderNotificationConsumer> logger)
    {
        _connectionManager = connectionManager;
        _config = config.Value;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("⏳ [OrderNotificationConsumer] Aguardando conexão para iniciar o envio de notificações...");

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

            // 2. Garante que a Fila de Notificações existe
            await channel.QueueDeclareAsync(
                queue: _config.OrderNotificationQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: stoppingToken
            );

            // 3. Faz o Bind da Fila de Notificação na mesma Exchange com a mesma Routing Key
            await channel.QueueBindAsync(
                queue: _config.OrderNotificationQueue,
                exchange: _config.ExchangeName,
                routingKey: _config.OrderRoutingKey,
                cancellationToken: stoppingToken
            );

            // 4. Quality of Service (QoS)
            await channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: 10,
                global: false,
                cancellationToken: stoppingToken
            );

            _logger.LogInformation(
                "📬 [OrderNotificationConsumer] Fila '{Queue}' conectada e pronta para disparar e-mails/notificações.",
                _config.OrderNotificationQueue
            );

            // 5. Configura o consumidor assíncrono
            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (sender, ea) =>
            {
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);
                var deliveryTag = ea.DeliveryTag;

                try
                {
                    var orderEvent = JsonSerializer.Deserialize<OrderCreatedEvent>(json);

                    if (orderEvent is not null)
                    {
                        using var scope = _serviceProvider.CreateScope();
                        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

                        _logger.LogInformation(
                            "📧 [OrderNotificationConsumer] Enviando e-mail de confirmação para {Email} (Pedido #{OrderId})...",
                            orderEvent.CustomerEmail,
                            orderEvent.OrderId
                        );

                        await notificationService.SendOrderCreatedNotificationAsync(
                            orderEvent.OrderId,
                            orderEvent.CustomerName,
                            orderEvent.CustomerEmail,
                            orderEvent.TotalAmount,
                            stoppingToken
                        );

                        _logger.LogInformation("✅ [OrderNotificationConsumer] Notificação enviada para {Email}!", orderEvent.CustomerEmail);
                    }

                    // 6. Confirmação manual
                    await channel.BasicAckAsync(deliveryTag: deliveryTag, multiple: false, cancellationToken: stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ [OrderNotificationConsumer] Falha ao enviar notificação Tag: {DeliveryTag}.", deliveryTag);
                    await channel.BasicNackAsync(deliveryTag: deliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                }
            };

            // 7. Inicia o consumo
            await channel.BasicConsumeAsync(
                queue: _config.OrderNotificationQueue,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken
            );

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("🛑 [OrderNotificationConsumer] Worker finalizado.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 [OrderNotificationConsumer] Erro crítico no worker.");
        }
    }
}
