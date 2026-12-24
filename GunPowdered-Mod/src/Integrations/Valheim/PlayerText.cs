// PlayerText.cs - shows a sentence of the rules in the player's language

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GunPowdered.Core;
using GunPowdered.Ui;
using KydlCore.Common;

namespace GunPowdered.Integrations.Valheim;

/// <summary>
///     The rules speak English (the tests read them); this turns a finished text into the player's language right where
///     it is shown. Expected outcome: every line that is in the text table translated, everything else unchanged.
/// </summary>
internal static class PlayerText
{
    private const int MostRemembered = 200;
    private static readonly Regex KeyHint = new(@"^(\[<color=yellow>.*?</color>\] )(.*)$");
    private static readonly Dictionary<string, string> Remembered = new();
    private static readonly TextMatch Table = new(UiText.En);

    /// <summary>
    ///     The text as the player reads it. Hover texts ask every frame, so finished texts are remembered (a countdown
    ///     makes a new one all the time: the memory is emptied when it is full).
    /// </summary>
    internal static string Shown(string english)
    {
        string text = english ?? "";
        if (!Remembered.TryGetValue(text, out string shown))
        {
            shown = string.Join("\n", text.Split('\n').Select(Line).ToArray());
            if (Remembered.Count >= MostRemembered)
            {
                Remembered.Clear();
            }

            Remembered[text] = shown;
            ModLog.Verbose($"PlayerText.Shown: '{text}', returns '{shown}'");
        }

        return shown;
    }

    private static string Line(string line)
    {
        Match hint = KeyHint.Match(line);
        string key = hint.Success ? hint.Groups[1].Value : "", english = hint.Success ? hint.Groups[2].Value : line;
        TextHit hit = Table.Find(english);
        // a value can be a sentence of the table itself: "Cannot start yet: Needs 2 more Water"
        string shown = key + (hit != null ? Loc.T(hit.Key, hit.Values.Select(Line).ToArray()) : english);
        ModLog.Verbose($"PlayerText.Line: '{line}', returns '{shown}'");
        return shown;
    }
}
