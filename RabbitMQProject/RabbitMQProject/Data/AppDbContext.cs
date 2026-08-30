using Microsoft.EntityFrameworkCore;
using RabbitMQProject.Models;

namespace RabbitMQProject.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Mapeamento da Entidade Order
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(o => o.Id);

            entity.Property(o => o.TotalAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(o => o.Status)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(o => o.CreatedAt)
                .IsRequired();

            // Mapeamento do Value Object / Owned Entity Customer nas colunas da tabela de pedidos
            entity.OwnsOne(o => o.Customer, customer =>
            {
                customer.Property(c => c.Id).HasColumnName("customer_id");
                customer.Property(c => c.Name).HasColumnName("customer_name").HasMaxLength(150).IsRequired();
                customer.Property(c => c.Email).HasColumnName("customer_email").HasMaxLength(150).IsRequired();
                customer.Property(c => c.Phone).HasColumnName("customer_phone").HasMaxLength(50);
            });

            // Relacionamento 1:N com OrderItem
            entity.HasMany(o => o.Items)
                .WithOne()
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relacionamento 1:N com OrderStatusHistory
            entity.HasMany(o => o.StatusHistory)
                .WithOne()
                .HasForeignKey(h => h.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Mapeamento da Entidade OrderItem
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("order_items");
            entity.HasKey(i => i.Id);

            entity.Property(i => i.ProductId).HasMaxLength(100).IsRequired();
            entity.Property(i => i.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(i => i.Quantity).IsRequired();
            entity.Property(i => i.UnitPrice).HasPrecision(18, 2).IsRequired();
            entity.Property(i => i.TotalPrice).HasPrecision(18, 2).IsRequired();
        });

        // Mapeamento do Histórico de Status
        modelBuilder.Entity<OrderStatusHistory>(entity =>
        {
            entity.ToTable("order_status_history");
            entity.HasKey(h => h.Id);

            entity.Property(h => h.Status)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(h => h.Timestamp).IsRequired();
            entity.Property(h => h.Note).HasMaxLength(500);
        });
    }
}
