namespace RabbitMQProject.Messaging;

/// <summary>
/// Contrato para publicação de eventos e mensagens no broker.
/// </summary>
public interface IMessagePublisher
{
    /// <summary>
    /// Publica uma mensagem na exchange com a routing key especificada.
    /// </summary>
    /// <typeparam name="T">Tipo do evento/mensagem</typeparam>
    /// <param name="exchange">Nome da Exchange de destino</param>
    /// <param name="routingKey">Routing Key para roteamento</param>
    /// <param name="message">Payload da mensagem</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    Task PublishAsync<T>(string exchange, string routingKey, T message, CancellationToken cancellationToken = default) where T : class;
}
