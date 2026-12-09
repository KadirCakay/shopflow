namespace ShopFlow.Application.Common.Exceptions;

/// <summary>
/// The requested resource does not exist, or it belongs to someone else (→ 404).
/// Returning 404 for other users' resources avoids leaking that the record exists.
/// </summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string resource, object key)
        : base($"{resource} '{key}' was not found.")
    {
    }

    public NotFoundException()
    {
    }

    public NotFoundException(string message)
        : base(message)
    {
    }

    public NotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
