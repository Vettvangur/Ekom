namespace Ekom.Exceptions;

/// <summary>
/// A product cannot be cached because its slug is missing.
/// </summary>
public sealed class MissingProductSlugException : InvalidOperationException
{
    public MissingProductSlugException()
    {
    }

    public MissingProductSlugException(string message) : base(message)
    {
    }

    public MissingProductSlugException(string message, Exception innerException) : base(message, innerException)
    {
    }

    public MissingProductSlugException(int productId, Guid productKey, string storeAlias)
        : base($"Slug is missing on product: {productId} UniqueId: {productKey} Store: {storeAlias}")
    {
    }
}
