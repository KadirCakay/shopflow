using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace ShopFlow.Application.Common.Interfaces;

/// <summary>
/// The application's view of the database. EF Core's DbContext already implements the
/// Unit of Work and Repository patterns, so the application uses it through this interface
/// instead of wrapping it in another repository layer.
/// </summary>
public interface IAppDbContext
{
    DatabaseFacade Database { get; }

    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
