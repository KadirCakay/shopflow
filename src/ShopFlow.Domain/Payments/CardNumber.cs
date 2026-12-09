namespace ShopFlow.Domain.Payments;

/// <summary>Card number helpers. Pure functions: nothing here stores or logs the number.</summary>
public static class CardNumber
{
    public const int MinLength = 12;
    public const int MaxLength = 19;

    /// <summary>Removes the spaces and dashes people type between digit groups.</summary>
    public static string Normalize(string? input) =>
        new((input ?? string.Empty).Where(c => c is not (' ' or '-')).ToArray());

    public static string Last4(string normalized) =>
        normalized.Length >= 4 ? normalized[^4..] : throw new ArgumentException("Card number is too short.", nameof(normalized));

    /// <summary>
    /// Luhn (mod 10) checksum. From the rightmost digit, double every second digit; if doubling gives
    /// a two-digit number, subtract 9. The number is valid when the total is divisible by 10.
    /// It catches typos (any single wrong digit, most swapped neighbours) before calling the bank.
    /// </summary>
    public static bool IsValidLuhn(string? number)
    {
        if (number is null || number.Length < MinLength || number.Length > MaxLength || !number.All(char.IsAsciiDigit))
        {
            return false;
        }

        var sum = 0;
        var doubleIt = false;
        for (var i = number.Length - 1; i >= 0; i--)
        {
            var digit = number[i] - '0';
            if (doubleIt)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            sum += digit;
            doubleIt = !doubleIt;
        }

        return sum % 10 == 0;
    }
}
