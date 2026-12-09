using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Domain.Addresses;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Favorites;
using ShopFlow.Domain.Orders;
using ShopFlow.Domain.Payments;
using ShopFlow.Domain.Reviews;
using ShopFlow.Infrastructure.Identity;
using ShopFlow.Infrastructure.Messaging;
using ShopFlow.Infrastructure.Orders;
using ShopFlow.Infrastructure.Persistence.Configurations;

namespace ShopFlow.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, TimeProvider timeProvider)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options), IAppDbContext
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Cart> Carts => Set<Cart>();

    public DbSet<Address> Addresses => Set<Address>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<Review> Reviews => Set<Review>();

    public DbSet<Favorite> Favorites => Set<Favorite>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        IdentityTableNames.Apply(builder);
        builder.HasSequence<long>(OrderNumberGenerator.SequenceName);

        // Ids are generated in memory (Guid v7). Telling EF they are never store-generated makes it
        // treat a new child found through a navigation (e.g. a new CartItem) as Added, not Modified.
        foreach (var entityType in builder.Model.GetEntityTypes().Where(t => typeof(Entity).IsAssignableFrom(t.ClrType)))
        {
            builder.Entity(entityType.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
        }
    }

    /// <summary>Sets CreatedAt/UpdatedAt from the injected clock (never DateTime.Now) on every save.</summary>
    private void StampTimestamps()
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        // A changed cart line means the cart (the aggregate root) changed too.
        var changedCartIds = ChangeTracker.Entries<CartItem>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => e.Entity.CartId)
            .ToHashSet();
        foreach (var cart in ChangeTracker.Entries<Cart>().Where(e => e.State == EntityState.Unchanged && changedCartIds.Contains(e.Entity.Id)))
        {
            cart.State = EntityState.Modified;
        }

        foreach (var entry in ChangeTracker.Entries<IHasTimestamps>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(e => e.CreatedAt).CurrentValue = now;
                entry.Property(e => e.UpdatedAt).CurrentValue = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(e => e.UpdatedAt).CurrentValue = now;
            }
        }
    }
}
