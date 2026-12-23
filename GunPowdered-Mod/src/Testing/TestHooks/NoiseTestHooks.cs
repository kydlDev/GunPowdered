// NoiseTestHooks.cs - D-149 lab hooks: the last gunpowder noise and how a creature reacted to it

// kydl:read-only-observer - test-only: reads what the gunpowder noise did to creatures (D-149); GunNoise does the
// alerting

using System;
using System.Collections.Generic;
using System.Reflection;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Infrastructure;
using GunPowdered.Integrations.Valheim;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>D-149 lab hooks: the last gunpowder noise and how a creature reacted to it.</summary>
internal static class NoiseTestHooks
{
    private static readonly AccessTools.FieldRef<MonsterAI, Character> Target =
        AccessTools.FieldRefAccess<MonsterAI, Character>("m_targetCreature");

    private static readonly AccessTools.FieldRef<MonsterAI, Vector3> LastKnown =
        AccessTools.FieldRefAccess<MonsterAI, Vector3>("m_lastKnownTargetPos");

    private static Vector3 _noiseAt;

    private static readonly Dictionary<string, float> _startDistance = new();

    /// <summary>"NOISE, alerted N" - the last gunpowder noise (GunNoise.LastNoise) and how many creatures it
    /// alerted.</summary>
    [TestHook("GunPowdered.noiseLast")]
    private static string Last()
    {
        ModLog.Verbose("NoiseTestHooks.Last()");
        string s = (GunNoise.LastNoise.Length > 0 ? GunNoise.LastNoise : "no noise yet") + ", alerted " +
                   GunNoise.LastAlerted;
        ModLog.Info("NoiseTestHooks.Last: returns " + s);
        return s;
    }

    /// <summary>
    ///     Remembers where the last dynamite blast was, so creatures' distances can be measured from it. Returns "noise
    ///     at ...".
    /// </summary>
    [TestHook("GunPowdered.noiseMarkBlast")]
    private static string MarkBlast()
    {
        ModLog.Verbose("NoiseTestHooks.MarkBlast()");
        _noiseAt = DynamiteCharge.LastBlast;
        _startDistance.Clear();
        string s = "noise at " + _noiseAt.ToString("0.0");
        ModLog.Verbose("NoiseTestHooks.MarkBlast: returns " + s);
        return s;
    }

    /// <summary>
    ///     The nearest living <paramref name="prefab" /> to the local player: "alerted A, target T, last known K m from
    ///     the blast, now D m from the blast".
    /// </summary>
    [TestHook("GunPowdered.noiseCreature")]
    private static string Creature(string prefab)
    {
        ModLog.Verbose("NoiseTestHooks.Creature(prefab=" + prefab + ")");
        MonsterAI best = Nearest(prefab);
        if (best == null)
        {
            ModLog.Verbose("NoiseTestHooks.Creature: no " + prefab + " - returns why");
            return "no " + prefab;
        }

        string s = Describe(best);
        ModLog.Info("NoiseTestHooks.Creature: " + prefab + " returns " + s);
        return s;
    }

    /// <summary>
    ///     T-030 (lab a17ab6: a `wait until` with `check: hook` + `regex` ended at once - the regex is not applied
    ///     there, lessons LESSONS_LEARNED 22): the hook computes the verdict so the suite compares a plain text with
    ///     `expect`. Expected outcome: "within" when the nearest <paramref name="prefab" /> is at most
    ///     <paramref name="metres" /> from the marked blast, otherwise "not within: " + what noiseCreature reports.
    /// </summary>
    [TestHook("GunPowdered.noiseCreatureWithin")]
    private static string Within(string prefab, double metres)
    {
        ModLog.Verbose("NoiseTestHooks.Within(prefab=" + prefab + ", metres=" + metres + ")");
        MonsterAI best = Nearest(prefab);
        if (best == null)
        {
            ModLog.Verbose("NoiseTestHooks.Within: no " + prefab + " - returns why");
            return "not within: no " + prefab;
        }

        if (Vector3.Distance(best.transform.position, _noiseAt) <= metres)
        {
            ModLog.Verbose("NoiseTestHooks.Within: returns within");
            return "within";
        }

        string s = "not within: " + Describe(best);
        if (ModLog.IsDue("NoiseTestHooks.Within", 1.0))
        {
            ModLog.Verbose("NoiseTestHooks.Within: returns " + s);
        }

        return s;
    }

    /// <summary>
    ///     a18g16-1 (full run): the Brute walked towards the blast (43.7 -> 43.2 m in 0.3 s) but started further out
    ///     than in earlier runs, so a fixed "within 33 m in 12 s" failed. What the test proves is that it HEADS for the
    ///     blast: the first call after noiseMarkBlast remembers how far the nearest <paramref name="prefab" /> is from
    ///     the blast; later calls return "closer" once it is at least <paramref name="metres" /> nearer, otherwise "not
    ///     closer: start S m, now N m" + what noiseCreature reports.
    /// </summary>
    [TestHook("GunPowdered.noiseCreatureCloser")]
    private static string Closer(string prefab, double metres)
    {
        ModLog.Verbose("NoiseTestHooks.Closer(prefab=" + prefab + ", metres=" + metres + ")");
        MonsterAI best = Nearest(prefab);
        if (best == null)
        {
            ModLog.Verbose("NoiseTestHooks.Closer: no " + prefab + " - returns why");
            return "not closer: no " + prefab;
        }

        float now = Vector3.Distance(best.transform.position, _noiseAt);
        if (!_startDistance.TryGetValue(prefab, out float start))
        {
            start = now;
            _startDistance[prefab] = now;
            ModLog.Info("NoiseTestHooks.Closer: " + prefab + " starts " + now.ToString("0.0") + " m from the blast");
        }

        if (start - now >= metres)
        {
            ModLog.Info("NoiseTestHooks.Closer: " + prefab + " " + start.ToString("0.0") + " -> " +
                        now.ToString("0.0") + " m - returns closer");
            return "closer";
        }

        string s = "not closer: start " + start.ToString("0.0") + " m, now " + now.ToString("0.0") + " m; " +
                   Describe(best);
        if (ModLog.IsDue("NoiseTestHooks.Closer", 1.0))
        {
            ModLog.Verbose("NoiseTestHooks.Closer: returns " + s);
        }

        return s;
    }

    /// <summary>
    ///     User 2026-11-23 ("re-read the logs"): DrakesTestLab keeps creatures from being alerted while its
    ///     [TestControls] CreaturesHostile is false (its prefix on BaseAI.SetAlerted), so in every noise test the
    ///     Brute's Alert() did nothing and it walked over instead of running - not what a player sees. The noise tests
    ///     switch it on (console testlab.hostile; the lab switches it off again between tests) and check it here. Reads
    ///     the lab's own flag. Expected outcome: "creatures hostile True|False" or "lab flag not found".
    /// </summary>
    [TestHook("GunPowdered.labHostile")]
    private static string LabHostile()
    {
        ModLog.Verbose("NoiseTestHooks.LabHostile()");
        Type t = AccessTools.TypeByName("DrakesTestLab.Bootstrap.CreatureHostilityState");
        FieldInfo f = t != null ? AccessTools.Field(t, "Enabled") : null;
        string s = f == null
            ? "lab flag not found"
            : "creatures hostile " + !(bool)f.GetValue(null); // Enabled = aggro suppressed
        ModLog.Info("NoiseTestHooks.LabHostile: returns " + s);
        return s;
    }

    private static string Describe(MonsterAI m)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"NoiseTestHooks.Describe(m={m})");
        }

        Character t = Target(m);
        Character c = m.GetComponent<Character>();
        Vector3 v = c != null ? c.GetVelocity() : Vector3.zero;
        // user 2026-11-23 ("re-read the logs"): position, speed and the AI settings that decide walk / run / circling,
        // so a slow Brute can be explained
        return
            $"alerted {m.IsAlerted()} (can be alerted {m.m_canBeAlerted}), target {(t != null ? t.m_name : "none")}, " +
                $"last known {Vector3.Distance(LastKnown(m), _noiseAt):0.0} m from the blast, now " +
                $"{Vector3.Distance(m.transform.position, _noiseAt):0.0} m from the blast, at " +
                $"{m.transform.position:0.0}, speed {new Vector3(v.x, 0f, v.z).magnitude:0.0} m/s, circle every " +
                $"{m.m_circleTargetInterval:0} s for {m.m_circleTargetDuration:0} s at {m.m_circleTargetDistance:0} m";
    }

    /// <summary>The nearest living <paramref name="prefab" /> to the local player, or null. Reads only.</summary>
    private static MonsterAI Nearest(string prefab)
    {
        if (RuleLog.Due("NoiseTestHooks.Nearest", RuleLog.StatusSeconds))
        {
            ModLog.Every("NoiseTestHooks.Nearest", RuleLog.StatusSeconds, $"NoiseTestHooks.Nearest(prefab={prefab})");
        }

        Player p = Player.m_localPlayer;
        MonsterAI best = null;
        float bestDist = float.MaxValue;
        foreach (BaseAI ai in BaseAI.BaseAIInstances)
        {
            var m = ai as MonsterAI;
            Character c = m != null ? m.GetComponent<Character>() : null;
            if (c == null || c.IsDead() || Utils.GetPrefabName(c.gameObject) != prefab || p == null)
            {
                if (RuleLog.Due("NoiseTestHooks.Nearest:131", RuleLog.StatusSeconds))
                {
                    ModLog.Every("NoiseTestHooks.Nearest:131", RuleLog.StatusSeconds,
                        "NoiseTestHooks.Nearest: skips to the next item (continue) because c == null || c.IsDead() " +
                            "|| Utils.GetPrefabName(c.gameObject) != prefab || p == null (line 131)");
                }

                continue;
            }

            float d = Vector3.Distance(c.transform.position, p.transform.position);
            if (d < bestDist)
            {
                best = m;
                bestDist = d;
            }
        }

        MonsterAI nearestResult = best;
        if (RuleLog.Due("NoiseTestHooks.Nearest:135", RuleLog.StatusSeconds))
        {
            ModLog.Every("NoiseTestHooks.Nearest:135", RuleLog.StatusSeconds,
                $"NoiseTestHooks.Nearest: returns {nearestResult} (line 135)");
        }

        return nearestResult;
    }
}
