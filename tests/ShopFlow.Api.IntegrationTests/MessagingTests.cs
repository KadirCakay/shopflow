using System.Net.Http.Json;
using System.Text.Json;
using RabbitMQ.Client;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Orders;
using ShopFlow.Contracts;

namespace ShopFlow.Api.IntegrationTests;

/// <summary>Order → outbox table → OutboxPublisher → real RabbitMQ. The test listens like the worker would.</summary>
[Collection(ApiCollection.Name)]
public class MessagingTests(ShopFlowApiFactory factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PlaceOrder_WhenPaid_PublishesOrderPlacedToRabbitMq()
    {
        await using var connection = await new ConnectionFactory { Uri = factory.RabbitMqUri }.CreateConnectionAsync(Ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: Ct);
        await channel.ExchangeDeclareAsync(MessagingTopology.EventsExchange, ExchangeType.Topic, durable: true, cancellationToken: Ct);
        var queue = (await channel.QueueDeclareAsync(cancellationToken: Ct)).QueueName; // temporary, exclusive
        await channel.QueueBindAsync(queue, MessagingTopology.EventsExchange, OrderPlaced.RoutingKey, cancellationToken: Ct);

        var order = await PlaceOrderAsync(ShopperClient.SuccessCard);

        var published = await WaitForOrderPlacedAsync(channel, queue, order.Id);
        published.ShouldNotBeNull($"no {OrderPlaced.RoutingKey} event for order {order.OrderNumber} within {Timeout.TotalSeconds} s");
        published.OrderNumber.ShouldBe(order.OrderNumber);
        published.TotalAmount.ShouldBe(order.TotalAmount);
        published.CustomerEmail.ShouldEndWith("@test.local");
        published.Lines.ShouldHaveSingleItem().Quantity.ShouldBe(2);
    }

    [Fact]
    public async Task PlaceOrder_WhenPaymentFails_PublishesNothing()
    {
        await using var connection = await new ConnectionFactory { Uri = factory.RabbitMqUri }.CreateConnectionAsync(Ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: Ct);
        await channel.ExchangeDeclareAsync(MessagingTopology.EventsExchange, ExchangeType.Topic, durable: true, cancellationToken: Ct);
        var queue = (await channel.QueueDeclareAsync(cancellationToken: Ct)).QueueName;
        await channel.QueueBindAsync(queue, MessagingTopology.EventsExchange, OrderPlaced.RoutingKey, cancellationToken: Ct);

        var declined = await PlaceOrderAsync(ShopperClient.DeclinedCard);
        var paid = await PlaceOrderAsync(ShopperClient.SuccessCard); // a later event proves the publisher ran

        (await WaitForOrderPlacedAsync(channel, queue, paid.Id)).ShouldNotBeNull();
        (await WaitForOrderPlacedAsync(channel, queue, declined.Id, TimeSpan.FromSeconds(1))).ShouldBeNull();
    }

    private async Task<OrderDto> PlaceOrderAsync(string card)
    {
        var admin = await factory.CreateAdminClientAsync(Ct);
        var tree = await admin.GetFromJsonAsync<List<CategoryDto>>("/api/categories", Ct);
        var created = await admin.PostAsJsonAsync(
            "/api/admin/products",
            new CreateProductRequest($"Messaging Test {Guid.NewGuid():N}", null, "Messaging test product", 30m, 10, tree![0].Id, null),
            Ct);
        var product = (await created.Content.ReadFromJsonAsync<ProductDetailDto>(Ct))!;

        var (client, _) = await factory.CreateCustomerClientAsync(Ct);
        var shopper = new ShopperClient(client);
        await shopper.AddToCartAsync(product.Id, 2, Ct);
        var response = await shopper.PlaceOrderAsync(await shopper.AddAddressAsync(Ct), Guid.NewGuid().ToString(), Ct, card);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrderDto>(TestJson.Options, Ct))!;
    }

    /// <summary>Polls the queue until the event for <paramref name="orderId"/> arrives (other tests publish too).</summary>
    private static async Task<OrderPlaced?> WaitForOrderPlacedAsync(IChannel channel, string queue, Guid orderId, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? Timeout);
        while (DateTime.UtcNow < deadline)
        {
            var message = await channel.BasicGetAsync(queue, autoAck: true, Ct);
            if (message is null)
            {
                await Task.Delay(100, Ct);
                continue;
            }

            var placed = JsonSerializer.Deserialize<OrderPlaced>(message.Body.Span, JsonSerializerOptions.Web);
            if (placed?.OrderId == orderId)
            {
                message.BasicProperties.ContentType.ShouldBe("application/json");
                return placed;
            }
        }

        return null;
    }
}
