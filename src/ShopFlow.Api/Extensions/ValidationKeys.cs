namespace ShopFlow.Api.Extensions;

/// <summary>
/// Field keys of a 400 response follow the JSON names the client sent ("card.cardHolderName"),
/// whether the error came from model binding or from FluentValidation.
/// </summary>
internal static class ValidationKeys
{
    public static string ToCamelCase(string propertyPath) =>
        string.Join('.', propertyPath.Split('.').Select(part =>
            part.Length == 0 ? part : char.ToLowerInvariant(part[0]) + part[1..]));
}
