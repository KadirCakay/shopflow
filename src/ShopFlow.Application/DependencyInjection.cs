using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Application.Addresses;
using ShopFlow.Application.Carts;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Favorites;
using ShopFlow.Application.Orders;
using ShopFlow.Application.Reports;
using ShopFlow.Application.Reviews;

namespace ShopFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        services.AddScoped<CatalogCache>();
        services.AddScoped<CategoryService>();
        services.AddScoped<ProductService>();
        services.AddScoped<AdminProductService>();
        services.AddScoped<CartService>();
        services.AddScoped<AddressService>();
        services.AddScoped<OrderService>();
        services.AddScoped<AdminOrderService>();
        services.AddScoped<ReportService>();
        services.AddScoped<ReviewService>();
        services.AddScoped<FavoriteService>();

        return services;
    }
}
