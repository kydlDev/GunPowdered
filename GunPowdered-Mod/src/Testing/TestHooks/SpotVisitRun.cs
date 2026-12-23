// SpotVisitRun.cs - User 2026-11-23: "all tests have to be made on all or a part of the coordinates I've ...

// kydl:read-only-observer - test-only: walks the player to real world spots and counts the mud the mod placed there;
// places nothing itself

using System.Linq;
using System.Collections;
using System.Collections.Generic;
using GunPowdered.Bootstrap;
using GunPowdered.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     User 2026-11-23: "all tests have to be made on all or a part of the coordinates I've given" - no generated
///     geysers / piles. The player visits real spots of the lab world (seed TestWorld,
///     Claude\shared\TestLab\templates\README.md "Known spots"). They lie far outside the baked area, so the first
///     visit makes the game generate the zone (ZoneSystem.SpawnLocation, Full) - the same path a player triggers, where
///     LocationMud places the mud. After each visit it counts GP_SulfurousMud within <see cref="CountMetres" /> and how
///     many lie under the water level.
/// </summary>
internal static class SpotVisitRun
{
    private const float ArriveHeight = 3f;
    private const float PollSeconds = 0.5f;

    private const float WaitLocation = 20f, WaitPlace = 6f, WaitBack = 3f, CountMetres = 25f;

    private static readonly Dictionary<string, Vector3[]> Spots = new()
    {
        ["geyser"] = new[]
        {
            new Vector3(-3575, 30, 971), new Vector3(-3573, 29, 872), new Vector3(-3271, 30, -745),
            new Vector3(-4415, 29, -964),
            new Vector3(-4532, 30, -1176), new Vector3(-4632, 31, -1196), new Vector3(-4607, 29, -1281),
            new Vector3(-1538, 29, -2663)
        },
        ["pileWet"] = new[]
        {
            new Vector3(-2423, 31, -11), new Vector3(-4427, 31, -1073), new Vector3(-4613, 31, -1141),
            new Vector3(-4718, 31, -1272),
            new Vector3(-3839, 31, 497), new Vector3(-3827, 31, 833), new Vector3(-3520, 31, 884),
            new Vector3(-3506, 31, 820)
        },
        ["pileDry"] = new[]
            { new Vector3(-1398, 192, 640), new Vector3(-1538, 259, 764), new Vector3(-1288, 183, 1209) }
    };

    private static int _left;
    private static string _kind = "";
    private static readonly List<(string location, int mud, int wet)> _seen = new();

    /// <summary>
    ///     Starts visiting the first <paramref name="count" /> spots of <paramref name="kind" /> (geyser, pileWet,
    ///     pileDry). Returns "started N" or why not.
    /// </summary>
    [TestHook("GunPowdered.visitSpots")]
    private static string Start(string kind, int count)
    {
        ModLog.Verbose("SpotVisitRun.Start(kind=" + kind + ", count=" + count + ")");
        if (_left > 0)
        {
            return "FAIL: a spot visit is still going (" + _left + " left)";
        }

        if (!Spots.TryGetValue(kind, out Vector3[] spots))
        {
            string start = "FAIL: no spots for " + kind;
            if (RuleLog.Due("SpotVisitRun.Start:39", RuleLog.StatusSeconds))
            {
                ModLog.Every("SpotVisitRun.Start:39", RuleLog.StatusSeconds,
                    $"SpotVisitRun.Start: returns {start} because !Spots.TryGetValue(kind, out var spots) (line 39)");
            }

            return start;
        }

        int n = Mathf.Clamp(count, 1, spots.Length);
        _kind = kind;
        _left = n;
        _seen.Clear();
        Plugin.Instance.StartCoroutine(Run(spots, n));
        string startResult = "started " + n;
        if (RuleLog.Due("SpotVisitRun.Start:43", RuleLog.StatusSeconds))
        {
            ModLog.Every("SpotVisitRun.Start:43", RuleLog.StatusSeconds,
                $"SpotVisitRun.Start: returns {startResult} (line 43)");
        }

        return startResult;
    }

    /// <summary>How many spots are left to visit (0 = done).</summary>
    [TestHook("GunPowdered.visitLeft")]
    private static int Left()
    {
        return _left;
    }

    /// <summary>
    ///     The verdict over the last visit: rule "mudEach" = every spot has mud; "mudEachWet" = every spot has mud and
    ///     all of it lies under water; "noMud" = no spot has mud. Returns "ok" or "bad: " + the first spot that breaks
    ///     the rule (with what was seen at every spot).
    /// </summary>
    [TestHook("GunPowdered.visitVerdict")]
    private static string Verdict(string rule)
    {
        string why = _seen.Select((s, i) => SpotFault(rule, i, s)).FirstOrDefault(fault => fault != null);
        if (_seen.Count == 0)
        {
            why = "no spot visited";
        }

        if (_left > 0)
        {
            why = "still visiting, " + _left + " left";
        }

        string all = string.Join("; ", _seen.ConvertAll(s => s.location + " mud " + s.mud + " wet " + s.wet));
        string verdict = why == null ? "ok" : "bad: " + why;
        ModLog.Info("SpotVisitRun: " + _kind + " verdict " + rule + " -> " + verdict + " (" + all + ")");
        return verdict;
    }

    private static string SpotFault(string rule, int i, (string location, int mud, int wet) s)
    {
        string fault = null;
        if (s.location == "none")
        {
            fault = "no location found";
        }
        else if ((rule == "noMud") != (s.mud == 0))
        {
            fault = s.mud + " mud";
        }
        else if (rule == "mudEachWet" && s.wet < s.mud)
        {
            fault = (s.mud - s.wet) + " of " + s.mud + " mud not under water";
        }
        else
        {
            // as the rule asks
        }

        ModLog.Verbose($"SpotVisitRun.SpotFault: spot {i}, {rule}, returns {fault ?? "none"}");
        return fault == null ? null : "spot " + i + " (" + s.location + "): " + fault;
    }

    private static IEnumerator Run(Vector3[] spots, int n)
    {
        for (int i = 0; i < n; i++)
        {
            Vector3 pos = spots[i];
            string tag = _kind + " #" + i;
            ModLog.Info($"SpotVisitRun: {tag} zone generated before the visit: {WasGenerated(pos)}");
            yield return CaveEntryRun.TravelTo(tag, pos + Vector3.up * ArriveHeight);
            Location loc = Location.GetLocation(pos, false);
            for (float waited = 0f; loc == null && waited < WaitLocation; waited += PollSeconds)
            {
                yield return new WaitForSeconds(0.5f);
                loc = Location.GetLocation(pos, false);
            }

            yield return new WaitForSeconds(WaitPlace); // LocationMud places 2 s after the location is generated
            Count(tag, pos, loc);
            TestArena.MovePlayer();
            yield return new WaitForSeconds(WaitBack);
            _left = n - i - 1;
        }

        _left = 0;
    }

    /// <summary>True when the player was elsewhere while the zone was generated.</summary>
    private static bool WasGenerated(Vector3 pos)
    {
        bool generated = ZoneSystem.instance != null && Traverse.Create(ZoneSystem.instance).Field("m_generatedZones")
            .Method("Contains", ZoneSystem.GetZone(pos)).GetValue<bool>();
        ModLog.Verbose($"SpotVisitRun.WasGenerated: {pos:0}, returns {generated}");
        return generated;
    }

    private static void Count(string tag, Vector3 pos, Location loc)
    {
        float sea = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : 30f;
        List<float> mud = Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None).Where(nv =>
                nv.name.StartsWith("GP_SulfurousMud") && Vector3.Distance(nv.transform.position, pos) <= CountMetres)
            .Select(nv => nv.transform.position.y).ToList();
        int wet = mud.Count(y => y < sea);
        string location = loc != null ? Utils.GetPrefabName(loc.gameObject) : "none";
        _seen.Add((location, mud.Count, wet));
        ModLog.Info($"SpotVisitRun: {tag} at {pos:0}: location {location}, mud {mud.Count} (under water {wet}) " +
                    $"within {CountMetres} m");
    }
}
