using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using ShopFlow.Domain.Addresses;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Favorites;
using ShopFlow.Domain.Orders;
using ShopFlow.Domain.Payments;
using ShopFlow.Domain.Reviews;

namespace ShopFlow.Application.Common.Interfaces;

/// <summary>
/// The application's view of the database. EF Core's DbContext already implements the
/// Unit of Work and Repository patterns, so the application uses it through this interface
/// instead of wrapping it in another repository layer.
/// </summary>
public interface IAppDbContext
{
    DbSet<Category> Categories { get; }

    DbSet<Product> Products { get; }

    DbSet<Cart> Carts { get; }

    DbSet<Address> Addresses { get; }

    DbSet<Order> Orders { get; }

    DbSet<Payment> Payments { get; }

    DbSet<Review> Reviews { get; }

    DbSet<Favorite> Favorites { get; }

    DatabaseFacade Database { get; }

    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
