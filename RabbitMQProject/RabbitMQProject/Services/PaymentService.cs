namespace RabbitMQProject.Services;

public class PaymentService : IPaymentService
{
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(ILogger<PaymentService> logger)
    {
        _logger = logger;
    }

    public async Task<PaymentResult> ProcessPaymentAsync(Guid orderId, decimal amount, string customerEmail, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("💳 [Pagamento] Iniciando processamento para o Pedido {OrderId} no valor de {Amount:C}...", orderId, amount);

        // Simula latência de rede/gateway de pagamento (1.5 segundos)
        await Task.Delay(1500, cancellationToken);

        // Se o valor for muito alto (ex: > R$ 50.000), simula recusa por antifraude para teste
        if (amount > 50000)
        {
            _logger.LogWarning("❌ [Pagamento] Pedido {OrderId} rejeitado pela análise de risco (Valor: {Amount:C}).", orderId, amount);
            return new PaymentResult(false, string.Empty, "Transação recusada por política antifraude.");
        }

        var transactionId = $"TX-{Guid.NewGuid().ToString()[..8].ToUpper()}";
        _logger.LogInformation("✅ [Pagamento] Pedido {OrderId} APROVADO com sucesso! Transação: {TransactionId}", orderId, transactionId);

        return new PaymentResult(true, transactionId, "Pagamento aprovado com sucesso.");
    }
}
