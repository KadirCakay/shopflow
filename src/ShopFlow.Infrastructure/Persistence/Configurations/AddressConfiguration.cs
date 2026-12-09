using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Domain.Addresses;
using ShopFlow.Infrastructure.Identity;

namespace ShopFlow.Infrastructure.Persistence.Configurations;

internal sealed class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Title).HasMaxLength(Address.TitleMaxLength).IsRequired();
        builder.Property(a => a.FullName).HasMaxLength(Address.FullNameMaxLength).IsRequired();
        builder.Property(a => a.Phone).HasMaxLength(Address.PhoneMaxLength).IsRequired();
        builder.Property(a => a.City).HasMaxLength(Address.CityMaxLength).IsRequired();
        builder.Property(a => a.District).HasMaxLength(Address.DistrictMaxLength).IsRequired();
        builder.Property(a => a.Line).HasMaxLength(Address.LineMaxLength).IsRequired();
        builder.Property(a => a.PostalCode).HasMaxLength(Address.PostalCodeMaxLength).IsRequired();
        builder.HasIndex(a => a.UserId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
