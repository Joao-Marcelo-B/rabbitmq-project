using RabbitMQProject.Models;

namespace RabbitMQProject.Services;

public class EmailNotificationService : INotificationService
{
    private readonly ILogger<EmailNotificationService> _logger;

    public EmailNotificationService(ILogger<EmailNotificationService> logger)
    {
        _logger = logger;
    }

    public async Task SendOrderCreatedNotificationAsync(Guid orderId, string customerName, string customerEmail, decimal totalAmount, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("📧 [Notificação] Preparando e-mail de confirmação para {CustomerEmail}...", customerEmail);

        // Simula tempo de envio de e-mail (1 segundo)
        await Task.Delay(1000, cancellationToken);

        _logger.LogInformation("✉️ [Notificação] E-mail enviado com sucesso para {CustomerEmail}! Pedido #{OrderId} no valor de {Amount:C} recebido.", customerEmail, orderId, totalAmount);
    }

    public async Task SendOrderStatusChangedNotificationAsync(Guid orderId, string customerEmail, OrderStatus newStatus, string? message = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("📧 [Notificação] Enviando atualização de status ({Status}) para {CustomerEmail}...", newStatus, customerEmail);

        await Task.Delay(800, cancellationToken);

        _logger.LogInformation("✉️ [Notificação] Cliente {CustomerEmail} notificado: Pedido #{OrderId} mudou para {Status}. Detalhes: {Message}", customerEmail, orderId, newStatus, message ?? "Sem observações adicionais");
    }
}
