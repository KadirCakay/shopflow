using System.Net;
using System.Net.Http.Json;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Addresses;
using ShopFlow.Application.Carts;
using ShopFlow.Application.Catalog;

namespace ShopFlow.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class CartAndAddressTests(ShopFlowApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal static readonly SaveAddressRequest Address =
        new("Home", "Test User", "+90 555 123 45 67", "Istanbul", "Kadikoy", "Moda Cd. No: 1", "34710");

    [Fact]
    public async Task Cart_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/api/cart", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CartFlow_AddUpdateRemoveAndClear()
    {
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);
        var book = await client.GetFromJsonAsync<ProductDetailDto>("/api/products/clean-code", Ct);
        var other = await client.GetFromJsonAsync<ProductDetailDto>("/api/products/yoga-mat-pro-6-mm", Ct);

        await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(book!.Id, 1), Ct);
        var added = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(book.Id, 1), Ct);
        var cart = await added.Content.ReadFromJsonAsync<CartDto>(Ct);
        cart!.Items.ShouldHaveSingleItem().Quantity.ShouldBe(2);
        cart.Subtotal.ShouldBe(book.Price * 2);

        await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(other!.Id, 1), Ct);
        var updated = await client.PutAsJsonAsync($"/api/cart/items/{book.Id}", new UpdateCartItemRequest(3), Ct);
        (await updated.Content.ReadFromJsonAsync<CartDto>(Ct))!.TotalQuantity.ShouldBe(4);

        var removed = await client.DeleteAsync(new Uri($"/api/cart/items/{other.Id}", UriKind.Relative), Ct);
        removed.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var cleared = await client.DeleteAsync(new Uri("/api/cart", UriKind.Relative), Ct);
        cleared.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetFromJsonAsync<CartDto>("/api/cart", Ct))!.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddToCart_MoreThanStock_Returns409()
    {
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);
        var product = await client.GetFromJsonAsync<ProductDetailDto>("/api/products/foldmax-z", Ct);

        var response = await client.PostAsJsonAsync(
            "/api/cart/items", new AddCartItemRequest(product!.Id, product.StockQuantity + 1), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task AddToCart_WithZeroQuantity_Returns400()
    {
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);

        var response = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(Guid.NewGuid(), 0), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Address_Create_Returns201WithLocation()
    {
        var (client, _) = await factory.CreateCustomerClientAsync(Ct);

        var response = await client.PostAsJsonAsync("/api/addresses", Address, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location!.ToString().ShouldContain("/api/addresses/");
    }

    [Fact]
    public async Task Address_OfAnotherUser_Returns404ForReadUpdateAndDelete()
    {
        var (owner, _) = await factory.CreateCustomerClientAsync(Ct);
        var (intruder, _) = await factory.CreateCustomerClientAsync(Ct);
        var created = await (await owner.PostAsJsonAsync("/api/addresses", Address, Ct)).Content.ReadFromJsonAsync<AddressDto>(Ct);

        var read = await intruder.GetAsync(new Uri($"/api/addresses/{created!.Id}", UriKind.Relative), Ct);
        var update = await intruder.PutAsJsonAsync($"/api/addresses/{created.Id}", Address, Ct);
        var delete = await intruder.DeleteAsync(new Uri($"/api/addresses/{created.Id}", UriKind.Relative), Ct);

        read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        update.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        delete.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
