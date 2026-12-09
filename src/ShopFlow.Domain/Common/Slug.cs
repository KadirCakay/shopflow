using System.Text;
using System.Text.RegularExpressions;

namespace ShopFlow.Domain.Common;

/// <summary>
/// URL-friendly identifiers such as "wireless-mouse". Turkish characters are transliterated
/// so that "Çalışma Masası" becomes "calisma-masasi".
/// </summary>
public static partial class Slug
{
    public const int MaxLength = 120;

    private const char CombiningDotAbove = '\u0307';

    public static string FromText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var builder = new StringBuilder(text.Length);
        var previousWasDash = true; // avoids a leading dash
        foreach (var ch in text.Trim().ToLowerInvariant())
        {
            if (ch == CombiningDotAbove)
            {
                continue; // "İ" lower-cases to "i" + U+0307 in some runtimes
            }

            var mapped = Transliterate(ch);
            if (char.IsAsciiLetterOrDigit(mapped))
            {
                builder.Append(mapped);
                previousWasDash = false;
            }
            else if (!previousWasDash)
            {
                builder.Append('-');
                previousWasDash = true;
            }
        }

        var slug = builder.ToString().TrimEnd('-');
        return slug.Length > MaxLength ? slug[..MaxLength].TrimEnd('-') : slug;
    }

    public static bool IsValid(string? slug) =>
        !string.IsNullOrEmpty(slug) && slug.Length <= MaxLength && SlugPattern().IsMatch(slug);

    internal static string Ensure(string? slug)
    {
        if (!IsValid(slug))
        {
            throw new DomainException(
                $"'{slug}' is not a valid slug. Use lowercase letters, digits and single dashes (max {MaxLength}).");
        }

        return slug!;
    }

    private static char Transliterate(char ch) => ch switch
    {
        'ç' => 'c',
        'ğ' => 'g',
        'ı' => 'i',
        'İ' => 'i',
        'ö' => 'o',
        'ş' => 's',
        'ü' => 'u',
        'â' => 'a',
        'î' => 'i',
        'û' => 'u',
        _ => ch,
    };

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();
}
