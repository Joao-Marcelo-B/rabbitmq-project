using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Scalar.AspNetCore;
using RabbitMQProject.Data;
using RabbitMQProject.Messaging;
using RabbitMQProject.Messaging.Consumers;
using RabbitMQProject.Repositories;
using RabbitMQProject.Services;

var builder = WebApplication.CreateBuilder(args);

// Configuração de Controladores e OpenAPI / Scalar
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Configuração do MySQL com Entity Framework Core (Pomelo)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não encontrada.");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseMySql(
        connectionString,
        ServerVersion.AutoDetect(connectionString),
        mySqlOptions =>
        {
            mySqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null
            );
        }
    );
});

// Configurações do RabbitMQ mapeadas a partir do appsettings.json
builder.Services.Configure<RabbitMqConfiguration>(
    builder.Configuration.GetSection(RabbitMqConfiguration.SectionName)
);

// Injeção de Dependências de Repositório e Serviços
builder.Services.AddScoped<IOrderRepository, MySqlOrderRepository>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<INotificationService, EmailNotificationService>();
builder.Services.AddScoped<IOrderService, OrderService>();

// Configuração de Mensageria (RabbitMQ vs In-Memory Fallback)
var useRabbitMq = builder.Configuration.GetValue<bool>("Messaging:UseRabbitMQ", true);

if (useRabbitMq)
{
    builder.Services.AddSingleton<RabbitMqConnectionManager>();
    builder.Services.AddScoped<IMessagePublisher, RabbitMqPublisher>();

    // Registra os consumidores em background (Workers)
    builder.Services.AddHostedService<OrderProcessingConsumer>();
    builder.Services.AddHostedService<OrderNotificationConsumer>();
}
else
{
    builder.Services.AddScoped<IMessagePublisher, InMemoryMessagePublisher>();
}

var app = builder.Build();

// Garante que as tabelas sejam criadas automaticamente na inicialização
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = services.GetRequiredService<AppDbContext>();
        logger.LogInformation("🗄️ Verificando e criando tabelas no MySQL (banco-teste)...");
        var databaseCreator = (RelationalDatabaseCreator)db.GetService<IRelationalDatabaseCreator>();
        
        try
        {
            databaseCreator.CreateTables();
            logger.LogInformation("✅ Tabelas criadas com sucesso no MySQL!");
        }
        catch (MySqlConnector.MySqlException ex) when (ex.Number == 1050) // Tabela já existe (ER_TABLE_EXISTS_ERROR)
        {
            logger.LogInformation("ℹ️ Tabelas já existem no MySQL.");
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ Erro ao inicializar o banco de dados MySQL.");
    }
}

// Configuração do Pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "RabbitMQ Order Processing API (MySQL)";
        options.Theme = ScalarTheme.Moon;
        options.ShowSidebar = true;
    });

    // Redireciona a raiz "/" para o Scalar
    app.MapGet("/", () => Results.Redirect("/scalar/v1")).ExcludeFromDescription();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();