using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Domain.Addresses;

namespace ShopFlow.Application.Addresses;

/// <summary>
/// Address book of the signed-in user. Every query filters by the user's id, so someone else's
/// address simply "does not exist" (404) — we never reveal that it exists with a 403.
/// </summary>
public sealed class AddressService(IAppDbContext db, ICurrentUser currentUser, IValidator<SaveAddressRequest> validator)
{
    public async Task<IReadOnlyList<AddressDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var addresses = await OwnAddresses().AsNoTracking().OrderBy(a => a.Title).ToListAsync(cancellationToken);
        return addresses.Select(a => a.ToDto()).ToList();
    }

    public async Task<AddressDto> GetAsync(Guid id, CancellationToken cancellationToken) =>
        (await FindAsync(id, cancellationToken)).ToDto();

    public async Task<AddressDto> CreateAsync(SaveAddressRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var address = new Address(
            currentUser.RequiredUserId,
            request.Title,
            request.FullName,
            request.Phone,
            request.City,
            request.District,
            request.Line,
            request.PostalCode);
        db.Addresses.Add(address);
        await db.SaveChangesAsync(cancellationToken);
        return address.ToDto();
    }

    public async Task<AddressDto> UpdateAsync(Guid id, SaveAddressRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var address = await FindAsync(id, cancellationToken);
        address.Update(request.Title, request.FullName, request.Phone, request.City, request.District, request.Line, request.PostalCode);
        await db.SaveChangesAsync(cancellationToken);
        return address.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var address = await FindAsync(id, cancellationToken);
        db.Addresses.Remove(address);
        await db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<Address> OwnAddresses()
    {
        var userId = currentUser.RequiredUserId;
        return db.Addresses.Where(a => a.UserId == userId);
    }

    private async Task<Address> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await OwnAddresses().FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
        ?? throw new NotFoundException("Address", id);
}
