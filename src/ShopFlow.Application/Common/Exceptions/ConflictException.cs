namespace ShopFlow.Application.Common.Exceptions;

/// <summary>A business rule conflicts with the current state of the system (→ 409).</summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message)
        : base(message)
    {
    }

    public ConflictException()
    {
    }

    public ConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
