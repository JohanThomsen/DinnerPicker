using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace DinnerPicker.Data.Picking;

/// <summary>One choice in the filter, such as rice, and the Danish words that mark it in a recipe.</summary>
/// <remarks>
/// Word lists are separated by spaces and match whole words, in any case. A * stands for any letters, because Danish
/// joins words: "*ris" is also "jasminris". Plain substrings will not do: "friskkværnet peber" is not rice.
/// </remarks>
public sealed class FoodType
{
    /// <summary>A stock or sauce is made of the food without being it.</summary>
    private const string StocksAndSauces = "*bouil* *fond *sauce *sovs";

    private readonly WordList _words;
    private readonly WordList _wordsAndTraces;

    /// <param name="id">Stored with the session, so never change it.</param>
    /// <param name="name">What people see.</param>
    /// <param name="words">The words that mark it. None for <see cref="FoodTypes.Vegetarian"/>.</param>
    /// <param name="butNot">Words that <paramref name="words"/> matches by accident.</param>
    /// <param name="traces">Words that only say there is a little of it, besides its stocks and sauces.</param>
    internal FoodType(string id, string name, string words, string butNot = "", string traces = "")
    {
        Id = id;
        Name = name;
        _words = new WordList(words, $"{butNot} {traces} {StocksAndSauces}");
        _wordsAndTraces = new WordList($"{words} {traces}", butNot);
    }

    public string Id { get; }
    public string Name { get; }

    /// <summary>The word says that the food is one of the ingredients.</summary>
    internal bool IsMarkedBy(string word) => _words.Contains(word);

    /// <summary>As <see cref="IsMarkedBy"/>, or that there is only a trace of it, such as fish sauce for fish.</summary>
    internal bool IsHintedAtBy(string word) => _wordsAndTraces.Contains(word);

    /// <summary>
    /// Remembers its answers: a draw looks at every word of every recipe, but there are only a few thousand
    /// different ones. Give it only words from the database, never what visitors type.
    /// </summary>
    private sealed class WordList(string words, string butNot)
    {
        private readonly Regex _words = ToRegex(words);
        private readonly Regex _butNot = ToRegex(butNot);
        private readonly ConcurrentDictionary<string, bool> _answers = new(StringComparer.OrdinalIgnoreCase);

        public bool Contains(string word) =>
            _answers.GetOrAdd(word, w => _words.IsMatch(w) && !_butNot.IsMatch(w));

        private static Regex ToRegex(string words) => new(
            $"^(?:{string.Join('|', words.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Replace("*", ".*")})$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
