// TextMatch.cs - finds the table entry of an English sentence, with the values that stand in its places

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace GunPowdered.Core;

/// <summary>
///     Finds which entry of the text table a finished English sentence came from. Pure. Expected outcome: the key and
///     the values of its {0}, {1} places; null for a sentence that is not in the table.
/// </summary>
internal sealed class TextMatch
{
    private const string Place = @"\\{\d}";
    private readonly List<KeyValuePair<Regex, string>> _patterns;

    private readonly Dictionary<string, string> _whole = new();

    internal TextMatch(IDictionary<string, string> table)
    {
        foreach (KeyValuePair<string, string> row in table.Where(row => !row.Value.Contains("{0}")))
        {
            _whole[row.Value] = row.Key;
        }

        // the entry with the most fixed letters first: "A {0} b c" before "{0} c"
        _patterns = table.Where(row => row.Value.Contains("{0}"))
            .OrderByDescending(row => Regex.Replace(row.Value, @"\{\d\}", "").Length)
            .Select(row => new KeyValuePair<Regex, string>(PatternOf(row.Value), row.Key)).ToList();
        RuleLog.Verbose($"TextMatch: {_whole.Count} whole sentences, {_patterns.Count} with values");
    }

    internal TextHit Find(string english)
    {
        TextHit hit = null;
        if (_whole.TryGetValue(english, out string key))
        {
            hit = new TextHit(key, new string[0]);
        }
        else
        {
            KeyValuePair<Regex, string> row = _patterns.FirstOrDefault(p => p.Key.IsMatch(english));
            if (row.Key != null)
            {
                GroupCollection found = row.Key.Match(english).Groups;
                hit = new TextHit(row.Value, Enumerable.Range(1, found.Count - 1).Select(i =>
                    found[i].Value).ToArray());
            }
        }

        RuleLog.Verbose($"TextMatch.Find: '{english}', returns {hit?.Key ?? "null"}");
        return hit;
    }

    private static Regex PatternOf(string text)
    {
        // Regex.Escape writes {0} as \{0}
        string pattern = "^" + Regex.Replace(Regex.Escape(text), Place, "(.+)") + "$";
        RuleLog.Verbose($"TextMatch.PatternOf: '{text}', returns {pattern}");
        return new Regex(pattern, RegexOptions.CultureInvariant);
    }
}

/// <summary>
///     The entry of a sentence and the values in its places, in the order they stand in the English text.
/// </summary>
internal sealed class TextHit
{
    internal TextHit(string key, string[] values)
    {
        Key = key;
        Values = values;
        RuleLog.Verbose($"TextHit: {key} with {values.Length} value(s)");
    }

    internal string Key { get; }
    internal string[] Values { get; }
}
