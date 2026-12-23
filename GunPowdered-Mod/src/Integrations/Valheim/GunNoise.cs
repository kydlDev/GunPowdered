// GunNoise.cs - D-149: the noise of gunpowder. Every hostile creature within the radius ...

// kydl:read-only-observer - alerts creatures through the game's own AI state (target, last known position, Alert); it
// does not move them itself

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GunPowdered.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.Valheim;

/// <summary>
///     D-149: the noise of gunpowder. Every hostile creature within the radius (NoiseRules.Reacts) is alerted, gets the
///     player who made the noise as its target and the noise's spot as the place it last knew the player at - the
///     game's MonsterAI then goes there (running, as it is alerted) and searches (as when it loses sight of a target),
///     and attacks the player when it hears or sees them. Some creatures (the Greydwarf Brute) circle their target now
///     and then on the way. (In DrakesTestLab with [TestControls] CreaturesHostile off, the lab blocks every alert: the
///     noise tests switch it on.) Only creatures whose AI runs on this client are changed (the AI owner); the player in
///     debug fly mode is not heard by the game, so creatures still go to the spot but do not find them.
/// </summary>
internal static class GunNoise
{
    private const double MissingLogSeconds = 600.0;

    private static readonly AccessTools.FieldRef<MonsterAI, Character> Target =
        AccessTools.FieldRefAccess<MonsterAI, Character>("m_targetCreature");

    private static readonly AccessTools.FieldRef<MonsterAI, Vector3> LastKnown =
        AccessTools.FieldRefAccess<MonsterAI, Vector3>("m_lastKnownTargetPos");

    private static readonly AccessTools.FieldRef<MonsterAI, bool> BeenAtLast =
        AccessTools.FieldRefAccess<MonsterAI, bool>("m_beenAtLastPos");

    /// <summary>How many creatures the last noise alerted, and what it was (test hooks).</summary>
    internal static int LastAlerted { get; private set; }

    internal static string LastNoise { get; private set; } = "";

    /// <summary>Alerts the creatures around <paramref name="at" />. Expected outcome: how many were alerted.</summary>
    internal static int Alert(Vector3 at, float radius, Character culprit, string what)
    {
        int alerted = 0;
        foreach (BaseAI ai in BaseAI.BaseAIInstances)
        {
            if (ai is MonsterAI monster && Hears(monster, at, radius, culprit))
            {
                Rouse(monster, at, culprit);
                alerted++;
            }
        }

        LastAlerted = alerted;
        LastNoise = what + " at " + at.ToString("0.0") + ", radius " + radius.ToString("0") + " m";
        ModLog.Info("GunNoise: " + LastNoise + " - " + alerted + " creature(s) alerted" +
                    (culprit != null ? ", hunting " + culprit.m_name : ""));
        return alerted;
    }

    /// <summary>True for a creature this client moves that reacts to the noise (NoiseRules.Reacts).</summary>
    private static bool Hears(MonsterAI monster, Vector3 at, float radius, Character culprit)
    {
        Character c = monster != null ? monster.GetComponent<Character>() : null;
        ZNetView view = c != null ? c.GetComponent<ZNetView>() : null;
        bool ours = view != null && view.IsValid() && view.IsOwner();
        bool hears = ours && NoiseRules.Reacts(Vector3.Distance(at, c.transform.position), radius,
            IsHostile(c, culprit), c.IsTamed(), c.IsDead(), Target(monster) != null);
        if (RuleLog.Take("GunNoise.Hears", RuleLog.StatusSeconds))
        {
            ModLog.Every("GunNoise.Hears", RuleLog.StatusSeconds,
                $"GunNoise.Hears: {(c != null ? c.name : "a destroyed creature")}, moved here {ours}, returns {hears}");
        }

        return hears;
    }

    private static bool IsHostile(Character c, Character culprit)
    {
        bool hostile = culprit != null ? BaseAI.IsEnemy(c, culprit) : c.m_faction != Character.Faction.Players;
        if (RuleLog.Take("GunNoise.IsHostile", RuleLog.StatusSeconds))
        {
            ModLog.Every("GunNoise.IsHostile", RuleLog.StatusSeconds,
                $"GunNoise.IsHostile: {c.name}, returns {hostile}");
        }

        return hostile;
    }

    private static void Rouse(MonsterAI monster, Vector3 at, Character culprit)
    {
        if (culprit != null)
        {
            Target(monster) = culprit;
        }

        LastKnown(monster) = at;
        BeenAtLast(monster) = false;
        monster.Alert();
        bool roused = monster.IsAlerted();
        if (!roused && RuleLog.Take("GunNoise.AlertPatches", MissingLogSeconds))
        {
            ModLog.Every("GunNoise.AlertPatches", MissingLogSeconds,
                "GunNoise: Alert() left it unalerted - Harmony patches on BaseAI.SetAlerted: " +
                PatchOwners(typeof(BaseAI), "SetAlerted") + "; on BaseAI.Alert: "
                    + PatchOwners(typeof(BaseAI), "Alert"));
        }

        ModLog.Verbose($"GunNoise.Rouse: {monster.name}, {Vector3.Distance(at, monster.transform.position):0.0} m " +
                       $"from it, alerted now {roused} (can be alerted {monster.m_canBeAlerted}), hunts players " +
                       monster.HuntPlayer());
    }

    // Diagnostics (user 2026-11-23: the Brute never stayed alerted): which mods patch a method. Expected outcome:
    // "owner (prefix|postfix), ..." or "none".
    private static string PatchOwners(Type type, string method)
    {
        MethodBase m = AccessTools.Method(type, method);
        Patches info = m != null ? Harmony.GetPatchInfo(m) : null;
        var parts = new List<string>();
        if (info != null)
        {
            parts.AddRange(info.Prefixes.Select(p => p.owner + " prefix " + p.PatchMethod.Name));
            parts.AddRange(info.Postfixes.Select(p => p.owner + " postfix " + p.PatchMethod.Name));
            parts.AddRange(info.Transpilers.Select(p => p.owner + " transpiler " + p.PatchMethod.Name));
        }

        string owners = parts.Count == 0 ? "none" : string.Join(", ", parts);
        ModLog.Verbose($"GunNoise.PatchOwners: {type.Name}.{method}, returns {owners}");
        return owners;
    }
}
