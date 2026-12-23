// StrictLoggingRulesTests.cs - this mod's own, stricter rules for exits and catches.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace GunPowdered.Tests.Integration;

/// <summary>
///     The stricter rules of this mod on top of LoggingRulesTests (user 2026-11-24, after visual-dynamite-kneel said
///     only "no free ground within reach"): an exit taken because of an if says why, every catch writes a line that is
///     always written, and a catch-all is the last resort and writes the stack trace.
/// </summary>
[TestFixture]
public class StrictLoggingRulesTests
{
    private static readonly Regex Signature =
        new(
            @"^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|internal|private|protected|static|override|virtual|sealed|unsafe|new" +
                @"|extern)\s+)*([\w<>\[\],\.\?]+(?:\s*<[^>]*>)?)\s+(\w+)\s*(<[^>]*>)?\s*\(.*\)\s*(?:where\s+[^{]*)?$");

    private static readonly Regex Exit =
        new(@"(?<![\w.])(?:yield\s+break;|continue;|break;|throw(?:\s+[^;]*)?;|return(?:\s+[^;]*)?;)");

    private static readonly Regex Condition = new(@"\bif\s*\(");

    // the guards in front of log lines ("if (RuleLog.IsOn())", "if (RuleLog.Due(...))") are not conditions of the exit
    private static readonly Regex LogGuard =
        new(@"if \((?:RuleLog|ModLog|CoreLog)\.\w+\((?:""[^""]*"",\s*[\d.]+d?)?\)\)");

    private static readonly Regex ReasonlessLog = new(@":\s*(?:returns|skips|leaves|stops)[^""]*\(line \d+\)""");
    private static readonly Regex CatchLine = new(@"\bcatch\b\s*(\(\s*([\w.]+)[^)]*\))?");
    private static readonly Regex CatchAll = new(@"^\s*(?:System\.)?Exception$");

    private static readonly HashSet<string> NotMethods = new()
    {
        "if", "for", "foreach", "while", "switch", "using", "lock", "catch", "return", "nameof", "typeof", "new",
        "else", "get", "set"
    };

    private sealed class Method
    {
        public int Close;
        public string File = "";
        public string Name = "";
        public int Open;
    }

    private static IEnumerable<string> SourceFiles()
    {
        return Directory.GetFiles(TestPaths.Src, "*.cs", SearchOption.AllDirectories)
            .Where(f => !IsLogListener(f) && Path.GetFileName(f) != "RuleLog.cs");
    }

    // code that receives every log line (a BepInEx ILogListener, Unity's logMessageReceived) must never log: each of
    // its own lines would come back to it and loop forever (KydlCore FlightListener, 2026-11-20: the log filled up and
    // Valheim did not start)
    private static bool IsLogListener(string file)
    {
        string text = File.ReadAllText(file);
        return text.Contains("ILogListener") || text.Contains("logMessageReceived");
    }

    private static List<Method> Methods(string file, string[] lines)
    {
        var found = new List<Method>();
        for (int i = 0; i + 1 < lines.Length; i++)
        {
            Match m = Signature.Match(lines[i]);
            bool statement = NotMethods.Contains(m.Groups[2].Value) || NotMethods.Contains(m.Groups[1].Value) ||
                             m.Groups[1].Value.Contains("=");
            if (!m.Success || statement || lines[i + 1].Trim() != "{")
            {
                continue;
            }

            int depth = 0, j = i + 1;
            for (; j < lines.Length; j++)
            {
                string code = Code(lines[j]);
                depth += code.Count(c => c == '{') - code.Count(c => c == '}');
                if (depth == 0)
                {
                    break;
                }
            }

            found.Add(new Method { File = file, Name = m.Groups[2].Value, Open = i + 1, Close = j });
        }

        return found;
    }

    private static string Code(string line)
    {
        int c = line.IndexOf("//", StringComparison.Ordinal);
        return c >= 0 ? line.Substring(0, c) : line;
    }

    private static bool Logs(string text)
    {
        return text.Contains("ModLog.") || text.Contains("RuleLog.");
    }

    private static bool LogsAlways(string text)
    {
        return text.Contains("ModLog.Warn(") || text.Contains("ModLog.Error(");
    }

    /// <summary>
    ///     Every exit of the method's own flow, with the code before it on its line (lambdas written on one line are
    ///     left out).
    /// </summary>
    private static IEnumerable<(string where, string code, string before, string prev)> Exits()
    {
        foreach (string f in SourceFiles())
        {
            string[] lines = File.ReadAllLines(f);
            foreach (Method m in Methods(f, lines))
            {
                for (int k = m.Open + 1; k < m.Close; k++)
                {
                    string code = Code(lines[k]);
                    if (code.Contains("yield return"))
                    {
                        continue;
                    }

                    Match e = Exit.Match(code);
                    if (!e.Success)
                    {
                        continue;
                    }

                    string before = code.Substring(0, e.Index);
                    if (before.Contains("=>"))
                    {
                        continue; // the exit of a lambda on this line
                    }

                    yield return (Path.GetFileName(f) + ":" + (k + 1) + " in " + m.Name, code, before,
                        Code(lines[k - 1]).Trim());
                }
            }
        }
    }

    /// <summary>
    ///     The statement above an exit, over all its lines (blank lines and closing braces of a log guard are skipped).
    /// </summary>
    private static string StatementAbove(string[] lines, int exit)
    {
        int last = exit - 1;
        while (last > 0 && Code(lines[last]).Trim() is "" or "}")
        {
            last--;
        }

        int first = last;
        while (first > 0 && !Regex.IsMatch(Code(lines[first - 1]).TrimEnd(), @"[;{}]$"))
        {
            first--;
        }

        return string.Join(" ", lines.Skip(first).Take(last - first + 1).Select(Code));
    }

    [Test]
    public void EveryLoopExitAndThrow_IsLogged()
    {
        var jump = new Regex(@"^\s*(?:continue;|break;|yield break;|throw\b)");
        var silent = new List<string>();
        foreach (string f in SourceFiles())
        {
            string[] lines = File.ReadAllLines(f);
            for (int k = 1; k < lines.Length; k++)
            {
                if (jump.IsMatch(Code(lines[k])) && !Logs(StatementAbove(lines, k)))
                {
                    silent.Add(Path.GetFileName(f) + ":" + (k + 1) + ": " + lines[k].Trim());
                }
            }
        }

        Assert.That(silent, Is.Empty,
            "continue / break / yield break / throw without a log line above it - no method may stop or skip " +
            "silently (user 2026-11-24)");
    }

    [Test]
    public void ConditionalExit_LogSaysWhy()
    {
        var reasonless = Exits().Where(x =>
                Condition.IsMatch(LogGuard.Replace(x.before, "")) && Logs(x.code) && ReasonlessLog.IsMatch(x.code) &&
                !x.code.Contains(" because "))
            .Select(x => x.where + ": " + x.code.Trim()).ToList();
        Assert.That(reasonless, Is.Empty,
            "an exit taken because of an if (...) must log that condition, not only what it returns (user 2026-11-24)");
    }

    /// <summary>
    ///     Each catch: where it is, its type (empty for a bare catch), its first lines, its body text, whether a
    ///     specific catch came first in the same try.
    /// </summary>
    private static IEnumerable<(string where, string type, string line, string body, bool specificBefore)> Catches()
    {
        foreach (string f in SourceFiles())
        {
            string[] lines = File.ReadAllLines(f);
            for (int k = 0; k < lines.Length; k++)
            {
                string code = Code(lines[k]);
                Match c = CatchLine.Match(code);
                if (!c.Success || !Regex.IsMatch(code, @"(^|[\s}])catch\b"))
                {
                    continue;
                }

                int depth = 0, j = k;
                bool opened = false;
                var body = new List<string>();
                for (; j < lines.Length; j++)
                {
                    string t = Code(lines[j]);
                    body.Add(t);
                    depth += t.Count(ch => ch == '{') - t.Count(ch => ch == '}');
                    if (t.Contains("{"))
                    {
                        opened = true;
                    }

                    if (opened && depth <= 0)
                    {
                        break;
                    }
                }

                bool specific = false;
                for (int i = k - 1; i >= 0 && i > k - 80; i--)
                {
                    string t = Code(lines[i]).Trim();
                    Match up = CatchLine.Match(t);
                    if (up.Success && Regex.IsMatch(t, @"(^|[\s}])catch\b") && up.Groups[2].Success &&
                        !CatchAll.IsMatch(up.Groups[2].Value))
                    {
                        specific = true;
                        break;
                    }

                    if (Regex.IsMatch(t, @"(^|\s)try\b"))
                    {
                        break;
                    }
                }

                yield return (Path.GetFileName(f) + ":" + (k + 1), c.Groups[2].Success ? c.Groups[2].Value : "",
                    string.Join("\n", lines.Skip(k).Take(4)), string.Join("\n", body), specific);
            }
        }
    }

    [Test]
    public void EveryCatch_WritesAnAlwaysOnLine()
    {
        var quiet = Catches().Where(c => !LogsAlways(c.body)).Select(c => c.where + ": " + c.line.Trim()).ToList();
        Assert.That(quiet, Is.Empty,
            "a catch must write ModLog.Warn or ModLog.Error - errors are always written, never only with debug on " +
                "(debug-first-coding-standards 2)");
    }

    [Test]
    public void CatchAll_IsTheLastResort()
    {
        var bad = new List<string>();
        foreach ((string where, string type, string line, string body, bool specificBefore) c in Catches())
        {
            bool all = c.type.Length == 0 || CatchAll.IsMatch(c.type);
            if (!all)
            {
                continue;
            }

            if (!c.specificBefore && !c.line.Contains("foreign code"))
            {
                bad.Add(c.where + ": no specific catch before the catch-all: " + c.line.Trim());
            }

            if (!c.body.Contains(".StackTrace") && !c.body.Contains(".ToString()"))
            {
                bad.Add(c.where + ": the catch-all does not write the stack trace: " + c.line.Trim());
            }
        }

        Assert.That(bad, Is.Empty,
            "catch (Exception) is the last resort: the exception that can happen gets its own catch first, and an " +
                "unexpected one shows where it came from (csharp-best-practices Error Handling; " +
                "debug-first-coding-standards 4)");
    }
}
