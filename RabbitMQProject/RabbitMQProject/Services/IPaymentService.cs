namespace RabbitMQProject.Services;

public interface IPaymentService
{
    Task<PaymentResult> ProcessPaymentAsync(Guid orderId, decimal amount, string customerEmail, CancellationToken cancellationToken = default);
}

public record PaymentResult(bool IsSuccess, string TransactionId, string Message);
