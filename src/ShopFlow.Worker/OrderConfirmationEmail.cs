using System.Globalization;
using System.Text;
using ShopFlow.Contracts;

namespace ShopFlow.Worker;

/// <summary>The order confirmation e-mail. A real system would send it through SMTP or an e-mail API.</summary>
internal sealed record OrderConfirmationEmail(string To, string Subject, string Body)
{
    public static OrderConfirmationEmail From(OrderPlaced order)
    {
        var body = new StringBuilder()
            .AppendLine(CultureInfo.InvariantCulture, $"Hi {order.CustomerName},")
            .AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"Thank you for your order {order.OrderNumber}. We received your payment.")
            .AppendLine();

        foreach (var line in order.Lines)
        {
            body.AppendLine(CultureInfo.InvariantCulture, $"  {line.Quantity} x {line.ProductName}  {Money(line.LineTotal)}");
        }

        body.AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"Total: {Money(order.TotalAmount)}")
            .AppendLine()
            .Append("ShopFlow");

        return new OrderConfirmationEmail(order.CustomerEmail, $"Your ShopFlow order {order.OrderNumber}", body.ToString());
    }

    // The app runs with InvariantGlobalization (no culture data in the container), so currency
    // formatting must not depend on a culture such as tr-TR.
    private static string Money(decimal amount) => amount.ToString("N2", CultureInfo.InvariantCulture) + " TRY";
}
