namespace RabbitMQProject.Models;

public enum OrderStatus
{
    /// <summary>
    /// Pedido acabou de ser recebido pela API e registrado no banco/repositório.
    /// </summary>
    Pending,

    /// <summary>
    /// Pedido está sendo processado assincronamente (pagamento, estoque, validações).
    /// </summary>
    Processing,

    /// <summary>
    /// Pagamento aprovado e estoque reservado com sucesso.
    /// </summary>
    Approved,

    /// <summary>
    /// Pedido rejeitado (ex: saldo insuficiente, fraude ou sem estoque).
    /// </summary>
    Rejected,

    /// <summary>
    /// Erro no fluxo de processamento.
    /// </summary>
    Failed
}
