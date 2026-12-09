namespace ShopFlow.Domain.Common;

/// <summary>
/// Thrown when a domain rule is violated (e.g. insufficient stock, invalid order state transition).
/// The API translates it into 409 Conflict.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }

    public DomainException()
    {
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
