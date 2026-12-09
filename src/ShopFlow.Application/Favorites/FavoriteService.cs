using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Domain.Favorites;

namespace ShopFlow.Application.Favorites;

/// <summary>
/// The signed-in user's favorites (wish list). Adding and removing are idempotent so that a heart button
/// can simply send "add" or "remove" without first checking the current state.
/// </summary>
public sealed class FavoriteService(IAppDbContext db, ICurrentUser currentUser, TimeProvider timeProvider)
{
    /// <summary>Upper bound that keeps the list (and the ids endpoint) small.</summary>
    public const int MaxFavorites = 200;

    /// <summary>Favorite products, most recently added first. Inactive products are hidden.</summary>
    public async Task<IReadOnlyList<ProductListItemDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.RequiredUserId;
        var productIds = db.Favorites.Where(f => f.UserId == userId);

        return await db.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .Join(productIds, p => p.Id, f => f.ProductId, (p, f) => new { Product = p, f.CreatedAt })
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => x.Product)
            .Select(ProductMappings.ToListItem(db.Reviews))
            .ToListAsync(cancellationToken);
    }

    /// <summary>Just the ids, so the storefront can fill in the heart icons on any product card.</summary>
    public async Task<IReadOnlyList<Guid>> GetIdsAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.RequiredUserId;
        return await db.Favorites
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => f.ProductId)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Guid productId, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequiredUserId;
        if (!await db.Products.AnyAsync(p => p.Id == productId && p.IsActive, cancellationToken))
        {
            throw new NotFoundException("Product", productId);
        }

        if (await db.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId, cancellationToken))
        {
            return;
        }

        if (await db.Favorites.CountAsync(f => f.UserId == userId, cancellationToken) >= MaxFavorites)
        {
            throw new ConflictException($"You can save up to {MaxFavorites} favorites. Remove some to add new ones.");
        }

        db.Favorites.Add(new Favorite(userId, productId, timeProvider.GetUtcNow().UtcDateTime));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (!cancellationToken.IsCancellationRequested)
        {
            // A parallel request saved the same favorite first: the result is what the caller asked for.
            db.ChangeTracker.Clear();
            if (!await db.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId, cancellationToken))
            {
                throw;
            }
        }
    }

    public async Task RemoveAsync(Guid productId, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequiredUserId;
        var favorite = await db.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == productId, cancellationToken);
        if (favorite is null)
        {
            return;
        }

        db.Favorites.Remove(favorite);
        await db.SaveChangesAsync(cancellationToken);
    }
}
