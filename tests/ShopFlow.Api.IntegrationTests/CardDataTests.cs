using System.Net.Http.Json;
using Npgsql;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Orders;

namespace ShopFlow.Api.IntegrationTests;

/// <summary>Business rule 7: the card number is never written to the database; only its last 4 digits.</summary>
[Collection(ApiCollection.Name)]
public class CardDataTests(ShopFlowApiFactory factory)
{
    private const string CardDigits = "4111111111111111";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PlaceOrder_DoesNotStoreTheCardNumberInAnyColumn()
    {
        var order = await PlaceOrderAsync();
        order.Payments.ShouldHaveSingleItem().CardLast4.ShouldBe("1111");

        // Search every text-like column of every table, so a column added later is covered too.
        var leaks = new List<string>();
        await using var connection = new NpgsqlConnection(factory.DatabaseConnectionString);
        await connection.OpenAsync(Ct);

        var columns = new List<(string Table, string Column)>();
        await using (var list = new NpgsqlCommand(
            """
            SELECT table_name, column_name FROM information_schema.columns
            WHERE table_schema = 'public' AND data_type IN ('text', 'character varying', 'character', 'jsonb')
            """,
            connection))
        await using (var reader = await list.ExecuteReaderAsync(Ct))
        {
            while (await reader.ReadAsync(Ct))
            {
                columns.Add((reader.GetString(0), reader.GetString(1)));
            }
        }

        foreach (var (table, column) in columns)
        {
            // Identifiers come from information_schema, not from user input; quoted to be safe.
            await using var search = new NpgsqlCommand(
                $"""SELECT count(*) FROM "{table}" WHERE "{column}"::text LIKE '%' || @card || '%'""", connection);
            search.Parameters.AddWithValue("card", CardDigits);
            if ((long)(await search.ExecuteScalarAsync(Ct))! > 0)
            {
                leaks.Add($"{table}.{column}");
            }
        }

        columns.ShouldContain(("payments", "card_last4"));
        leaks.ShouldBeEmpty();
    }

    private async Task<OrderDto> PlaceOrderAsync()
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var tree = await admin.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Ct);
        var created = await admin.PostAsJsonAsync(
            "/api/admin/products",
            new CreateProductRequest($"Card Test {Guid.NewGuid():N}", null, "Card test product", 10m, 5, tree![0].Id, null),
            Ct);
        var product = (await created.Content.ReadFromJsonAsync<ProductDetailDto>(Ct))!;

        var (client, _) = await factory.CreateCustomerClientAsync(Ct);
        var shopper = new ShopperClient(client);
        await shopper.AddToCartAsync(product.Id, 1, Ct);
        var response = await shopper.PlaceOrderAsync(await shopper.AddAddressAsync(Ct), Guid.NewGuid().ToString(), Ct, CardDigits);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct))!;
    }
}
