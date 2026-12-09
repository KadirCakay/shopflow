using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Application.Addresses;
using ShopFlow.Application.Carts;
using ShopFlow.Application.Catalog;

namespace ShopFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        services.AddScoped<CategoryService>();
        services.AddScoped<ProductService>();
        services.AddScoped<AdminProductService>();
        services.AddScoped<CartService>();
        services.AddScoped<AddressService>();

        return services;
    }
}
