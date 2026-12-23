// RuleLog.cs - Debug logging for the pure code (Core and the features' Domain): PROJECT_RULES 8 ...

using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace GunPowdered.Core;

/// <summary>
///     Debug logging for the pure code (Core and the features' Domain): PROJECT_RULES 8 "every method logs". The pure
///     code is also compiled into the unit tests, which run without the game, BepInEx or KydlCore, so it cannot call
///     ModLog itself. Plugin.Awake connects this to ModLog (Sink / DebugOn); in the unit tests nothing is connected and
///     every call does nothing.
/// </summary>
public static class RuleLog
{
    private const double MillisecondsPerSecond = 1000d;
    private const int MostKeys = 4000;
    private const int LongestText = 160;

    /// <summary>Seconds between two lines of the same key in code that runs often.</summary>
    internal const double StatusSeconds = 2d;

    private static readonly Dictionary<string, long> LastWritten = new();
    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    private static readonly Dictionary<string, long> DueLast = new();

    /// <summary>Where the lines go (ModLog.Verbose in the game; null in the unit tests).</summary>
    public static Action<string> Sink { get; set; }

    /// <summary>Whether debug logging is on ([DebugLog] Enable in the game; null = off).</summary>
    public static Func<bool> DebugOn { get; set; }

    /// <summary>
    ///     True when a line would be written: callers check it before building the text, so a game with debug logging
    ///     off pays nothing.
    /// </summary>
    public static bool On => Sink != null && DebugOn != null && DebugOn();

    /// <summary>
    ///     Same as <see cref="On" /> as a method call, so mutation testing can leave the log guard out (quality.json
    ///     ignoreMethods; D-133).
    /// </summary>
    public static bool IsOn()
    {
        return On;
    }

    /// <summary>Writes the line when debug logging is on.</summary>
    public static void Verbose(string message)
    {
        if (On)
        {
            Sink(message);
        }
    }

    /// <summary>
    ///     Writes the line at most once per <paramref name="seconds" /> for this key (code that runs every frame).
    ///     Expected outcome: true when written.
    /// </summary>
    public static bool Every(string key, double seconds, string message)
    {
        if (!On)
        {
            return false;
        }

        long now = Clock.ElapsedMilliseconds;
        lock (LastWritten)
        {
            if (LastWritten.TryGetValue(key, out long last) && now - last < seconds * MillisecondsPerSecond)
            {
                return false;
            }

            LastWritten[key] = now;
        }

        Sink(message);
        return true;
    }

    /// <summary>
    ///     D-147 / PROJECT_RULES 38: the guard for a log line in per-frame code. True at most once per
    ///     <paramref name="seconds" /> per key, and only with debug logging on - the caller builds the text and calls
    ///     ModLog / RuleLog only then, so per-frame code pays a dictionary lookup, no text, no stack walk (ModLog
    ///     resolves the calling mod by one). Its own table, so the Every call it guards still writes. Expected outcome:
    ///     true when due.
    /// </summary>
    public static bool Due(string key, double seconds)
    {
        if (!On)
        {
            return false;
        }

        long now = Clock.ElapsedMilliseconds;
        lock (DueLast)
        {
            if (DueLast.TryGetValue(key, out long last) && now - last < seconds * MillisecondsPerSecond)
            {
                return false;
            }

            if (DueLast.Count > MostKeys)
            {
                DueLast.Clear();
            }

            DueLast[key] = now;
        }

        return true;
    }

    /// <summary>
    ///     A value as one short log text: line breaks become " | ", at most 160 characters (then "... (N chars)"), and
    ///     "CHECK OFF" is written "CHECK_OFF" - a logged value (a flight recorder dump, a log line passed on) must not
    ///     count as a real failed check (rule log check common.no-check-off).
    /// </summary>
    public static string Shown(object value)
    {
        string text = value == null ? "null" : value.ToString();
        text = text.Replace("\r\n", " | ").Replace("\n", " | ").Replace("\r", " | ").Replace("CHECK OFF", "CHECK_OFF");
        return text.Length <= LongestText ? text : text.Substring(0, LongestText) + "... (" + text.Length + " chars)";
    }
}
