using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace RabbitMQProject.Messaging;

/// <summary>
/// Implementação do publicador de mensagens para o RabbitMQ.
/// </summary>
public class RabbitMqPublisher : IMessagePublisher
{
    private readonly RabbitMqConnectionManager _connectionManager;
    private readonly RabbitMqConfiguration _config;
    private readonly ILogger<RabbitMqPublisher> _logger;

    public RabbitMqPublisher(
        RabbitMqConnectionManager connectionManager,
        IOptions<RabbitMqConfiguration> config,
        ILogger<RabbitMqPublisher> logger)
    {
        _connectionManager = connectionManager;
        _config = config.Value;
        _logger = logger;
    }

    public async Task PublishAsync<T>(string exchange, string routingKey, T message, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            // 1. Obtém ou estabelece a conexão aberta com o broker
            var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

            // 2. Abre um canal (channel) dedicado para a publicação
            await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

            // 3. Garante que a Exchange existe (Idempotente: se já existir, não duplica)
            await channel.ExchangeDeclareAsync(
                exchange: exchange,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken
            );

            // 4. Serializa o objeto da mensagem em JSON (UTF-8 bytes)
            var json = JsonSerializer.Serialize(message);
            var body = JsonSerializer.SerializeToUtf8Bytes(message);

            // 5. Configura as propriedades da mensagem (Persistência, Headers, MessageId, etc.)
            var properties = new BasicProperties
            {
                DeliveryMode = DeliveryModes.Persistent, // Garante que a mensagem seja gravada em disco
                ContentType = "application/json",
                MessageId = Guid.NewGuid().ToString(),
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            };

            // 6. Publica a mensagem na Exchange com a Routing Key informada
            await channel.BasicPublishAsync(
                exchange: exchange,
                routingKey: routingKey,
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken
            );

            _logger.LogInformation(
                "🚀 [RabbitMQ Publisher] Mensagem enviada com sucesso!" +
                "\n  Exchange: {Exchange}" +
                "\n  Routing Key: {RoutingKey}" +
                "\n  Message ID: {MessageId}" +
                "\n  Payload: {Payload}",
                exchange,
                routingKey,
                properties.MessageId,
                json
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ [RabbitMQ Publisher] Falha ao publicar mensagem na Exchange '{Exchange}'.", exchange);
            throw;
        }
    }
}
