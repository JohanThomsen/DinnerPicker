using System.Text.RegularExpressions;

namespace DinnerPicker.Data.Picking;

/// <summary>Turns ingredient lines such as "500 g kartofler, i tern" into the names on a card: "Kartofler".</summary>
public static partial class MainIngredients
{
    public const int Count = 6;

    /// <summary>The first names, without duplicates and without what every kitchen has.</summary>
    public static IReadOnlyList<string> From(IEnumerable<string> lines) =>
        [.. lines
            .Where(IsMain)
            .Select(Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(Count)];

    /// <summary>Whether the line says something about the dish, unlike "½ tsk Salt til ris".</summary>
    internal static bool IsMain(string line) => Name(line) is { Length: > 0 } name && !InEveryKitchen().IsMatch(name);

    /// <summary>The ingredient without its amount and preparation notes, or "" when nothing is left.</summary>
    public static string Name(string line)
    {
        var name = Amount().Replace(line.Trim(), "");
        name = Notes().Replace(name, "").Trim(' ', '*', '.', '-');
        return name.Length == 0 ? "" : char.ToUpperInvariant(name[0]) + name[1..];
    }

    /// <summary>
    /// "½ ", "1-2 spsk ", "1 øko ", "efter behov " and also a lone "g ", which HelloFresh has when the amount is missing.
    /// </summary>
    [GeneratedRegex(
        """
        ^(?:ca\.?\s+)?
        (?:[\d½¼¾⅓⅔⅛.,/x–-]+\s*)*
        (?:(?:g|kg|ml|cl|dl|l|liter|cm|tsk|spsk|stk|poser?|pakker?|dåser?|bakker?|bundt|fed|håndfulde?|knivspids
            |stængler|stængel|skiver?|drys|dryp|nip|dråber|ark|øko|friske?|efter\ behov)\.?\s+)*
        """, RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex Amount();

    /// <summary>From the first comma, parenthesis or word that starts a note, to the end of the line.</summary>
    [GeneratedRegex(
        """
        (?:\s*[,(;]
        |\s+-\s
        |\.\s
        |\s+m\.
        |\s+\d+\s?%
        |\s+(?:til|eller|fra|uden|fx|ca|på\ dåse|i\ (?:vand|olie|tern|skiver)|med\ (?:skind|ben|skal))\b
        ).*
        """,
        RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex Notes();

    /// <summary>Salt, pepper, water, sugar and oil say nothing about a dish.</summary>
    [GeneratedRegex(
        @"^(?:\w*salt(?:\s+og\s.*)?|(?:\w+\s+)?peber|(?:\w+\s+)?\w*vand|sukker|\w*olie|derudover|til\s.*)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InEveryKitchen();
}
