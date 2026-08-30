using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace RabbitMQProject.Messaging;

/// <summary>
/// Gerencia a conexão singleton com o servidor RabbitMQ.
/// </summary>
public class RabbitMqConnectionManager : IAsyncDisposable
{
    private readonly RabbitMqConfiguration _config;
    private readonly ILogger<RabbitMqConnectionManager> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;

    public RabbitMqConnectionManager(IOptions<RabbitMqConfiguration> config, ILogger<RabbitMqConnectionManager> logger)
    {
        _config = config.Value;
        _logger = logger;
    }

    /// <summary>
    /// Retorna uma conexão aberta com o broker RabbitMQ, criando uma se ainda não existir.
    /// </summary>
    public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (_connection is { IsOpen: true })
        {
            return _connection;
        }

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_connection is { IsOpen: true })
            {
                return _connection;
            }

            _logger.LogInformation("🔌 Conectando ao RabbitMQ em {Host}:{Port}...", _config.HostName, _config.Port);

            var factory = new ConnectionFactory
            {
                HostName = _config.HostName,
                Port = _config.Port,
                UserName = _config.UserName,
                Password = _config.Password,
                VirtualHost = _config.VirtualHost,
                ClientProvidedName = "RabbitMQProject.WebAPI"
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            _logger.LogInformation("✅ Conexão estabelecida com sucesso com o RabbitMQ!");

            return _connection;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Falha ao conectar ao RabbitMQ em {Host}:{Port}.", _config.HostName, _config.Port);
            throw;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }
        _lock.Dispose();
    }
}
