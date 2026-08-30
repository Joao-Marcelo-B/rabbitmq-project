namespace RabbitMQProject.Messaging;

public class RabbitMqConfiguration
{
    public const string SectionName = "RabbitMQ";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";

    public string ExchangeName { get; set; } = "orders.exchange";
    public string OrderProcessingQueue { get; set; } = "order.processing.queue";
    public string OrderNotificationQueue { get; set; } = "order.notification.queue";
    public string OrderRoutingKey { get; set; } = "order.created";
    public string DeadLetterExchangeName { get; set; } = "orders.dlx.exchange";
    public string DeadLetterQueueName { get; set; } = "order.deadletter.queue";
}
