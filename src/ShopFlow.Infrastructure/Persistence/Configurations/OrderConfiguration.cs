using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Domain.Addresses;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Orders;
using ShopFlow.Domain.Payments;
using ShopFlow.Infrastructure.Identity;

namespace ShopFlow.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public const int StatusMaxLength = 20;

    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(o => o.Id);
        builder.Property(o => o.OrderNumber).HasMaxLength(Order.OrderNumberMaxLength).IsRequired();
        builder.HasIndex(o => o.OrderNumber).IsUnique();

        // Stored as text ("Paid") rather than a number: readable in SQL and safe if the enum is reordered.
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(StatusMaxLength);
        builder.Property(o => o.TotalAmount).HasPrecision(18, 2);
        builder.Property(o => o.IdempotencyKey).HasMaxLength(Order.IdempotencyKeyMaxLength).IsRequired();
        builder.Property(o => o.Version).IsRowVersion();

        // The same key may be used by different users, but never twice by the same user.
        builder.HasIndex(o => new { o.UserId, o.IdempotencyKey }).IsUnique();

        // "My orders": WHERE user_id = @me ORDER BY created_at DESC → read the index backwards, no sort.
        builder.HasIndex(o => new { o.UserId, o.CreatedAt });

        // Admin list: WHERE status = @status ORDER BY created_at DESC (status first: it is the equality filter).
        builder.HasIndex(o => new { o.Status, o.CreatedAt });

        // Sales report: range filter on paid_at. Partial index: unpaid orders (paid_at IS NULL) are left out.
        builder.HasIndex(o => o.PaidAt).HasFilter("paid_at IS NOT NULL");

        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);

        // Owned type: the address columns live in the orders table (shipping_address_city, ...).
        builder.OwnsOne(o => o.ShippingAddress, address =>
        {
            address.Property(a => a.FullName).HasMaxLength(Address.FullNameMaxLength).IsRequired();
            address.Property(a => a.Phone).HasMaxLength(Address.PhoneMaxLength).IsRequired();
            address.Property(a => a.City).HasMaxLength(Address.CityMaxLength).IsRequired();
            address.Property(a => a.District).HasMaxLength(Address.DistrictMaxLength).IsRequired();
            address.Property(a => a.Line).HasMaxLength(Address.LineMaxLength).IsRequired();
            address.Property(a => a.PostalCode).HasMaxLength(Address.PostalCodeMaxLength).IsRequired();
        });
        builder.Navigation(o => o.ShippingAddress).IsRequired();

        builder.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items", t => t.HasCheckConstraint("ck_order_items_quantity_positive", "quantity > 0"));
        builder.HasKey(i => i.Id);
        builder.Property(i => i.ProductName).HasMaxLength(Product.NameMaxLength).IsRequired();
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);
        builder.Property(i => i.LineTotal).HasPrecision(18, 2);
        builder.HasOne<Product>().WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Amount).HasPrecision(18, 2);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(OrderConfiguration.StatusMaxLength);
        builder.Property(p => p.Provider).HasMaxLength(Payment.ProviderMaxLength).IsRequired();
        builder.Property(p => p.ProviderTransactionId).HasMaxLength(Payment.TransactionIdMaxLength);
        builder.Property(p => p.FailureReason).HasMaxLength(Payment.FailureReasonMaxLength);
        builder.Property(p => p.CardLast4).HasMaxLength(4).IsFixedLength().IsRequired();
        builder.HasOne<Order>().WithMany().HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);
    }
}
