using Microsoft.AspNetCore.Mvc;
using RabbitMQProject.DTOs;
using RabbitMQProject.Services;

namespace RabbitMQProject.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(IOrderService orderService, ILogger<OrdersController> logger)
    {
        _orderService = orderService;
        _logger = logger;
    }

    /// <summary>
    /// Lista todos os pedidos registrados no sistema.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<OrderResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var orders = await _orderService.GetAllOrdersAsync();
        return Ok(orders);
    }

    /// <summary>
    /// Consulta os detalhes e o status atual de um pedido pelo ID.
    /// </summary>
    /// <param name="id">ID do pedido (GUID)</param>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OrderResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var order = await _orderService.GetOrderByIdAsync(id);
        if (order is null)
        {
            return NotFound(new { message = $"Pedido com ID '{id}' não foi encontrado." });
        }

        return Ok(order);
    }

    /// <summary>
    /// Cria um novo pedido usando o fluxo ASSÍNCRONO orientado a eventos (RabbitMQ).
    /// Salva o pedido com status 'Pending' e despacha para o Message Broker, retornando imediatamente.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto request, CancellationToken cancellationToken)
    {
        if (request.Items == null || request.Items.Count == 0)
        {
            return BadRequest(new { message = "O pedido precisa conter ao menos 1 item." });
        }

        var order = await _orderService.CreateOrderAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    /// <summary>
    /// Simula a criação de um pedido pelo fluxo SÍNCRONO tradicional (Sem mensageria).
    /// Executa pagamento e notificações na mesma requisição, gerando latência perceptível (~3.5s).
    /// Use para comparar a performance e o desacoplamento antes e depois do RabbitMQ!
    /// </summary>
    [HttpPost("sync-simulation")]
    [ProducesResponseType(typeof(OrderResponseDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateOrderSyncSimulation([FromBody] CreateOrderDto request, CancellationToken cancellationToken)
    {
        if (request.Items == null || request.Items.Count == 0)
        {
            return BadRequest(new { message = "O pedido precisa conter ao menos 1 item." });
        }

        var order = await _orderService.SimulateSynchronousProcessingAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }
}
