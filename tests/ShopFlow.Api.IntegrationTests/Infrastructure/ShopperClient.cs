using System.Net.Http.Json;
using ShopFlow.Application.Addresses;
using ShopFlow.Application.Carts;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Orders;

namespace ShopFlow.Api.IntegrationTests.Infrastructure;

/// <summary>Small helper around an authenticated customer client for checkout scenarios.</summary>
public sealed class ShopperClient(HttpClient client)
{
    public const string SuccessCard = "4111 1111 1111 1111";
    public const string DeclinedCard = "4000 0000 0000 0002";

    public HttpClient Http => client;

    public async Task<Guid> AddAddressAsync(CancellationToken ct)
    {
        var response = await client.PostAsJsonAsync("/api/addresses", CartAndAddressTests.Address, ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AddressDto>(ct))!.Id;
    }

    public async Task AddToCartAsync(Guid productId, int quantity, CancellationToken ct)
    {
        var response = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(productId, quantity), ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<ProductDetailDto> GetProductAsync(string slug, CancellationToken ct) =>
        (await client.GetFromJsonAsync<ProductDetailDto>($"/api/products/{slug}", ct))!;

    public Task<HttpResponseMessage> PlaceOrderAsync(Guid addressId, string? idempotencyKey, CancellationToken ct, string card = SuccessCard)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
        {
            Content = JsonContent.Create(new CreateOrderRequest(addressId, new PaymentCardRequest(card, "TEST USER", 12, 2030, "123"))),
        };
        if (idempotencyKey is not null)
        {
            request.Headers.Add(IdempotencyKey.HeaderName, idempotencyKey);
        }

        return client.SendAsync(request, ct);
    }
}
