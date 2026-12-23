// DamageWatchTestPatch.cs - T-009l diagnostic (Claude-Agent-10): the dynamite charges hurt a lab Troll about 2.44x ...

// kydl:read-only-observer - TEST ONLY: patched in at run time by the lab hook creatureDamageWatch; logs the hits one
// watched creature takes, changes nothing

using System;
using System.Reflection;
using GunPowdered.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     T-009l diagnostic (Claude-Agent-10): the dynamite charges hurt a lab Troll about 2.44x more than configured.
///     This logs every hit the watched creature takes as it arrives (before the game's backstab / stagger /
///     resistances) and its health right after, so a run shows how many hits there are and what each carried. Not a
///     [HarmonyPatch] class: applied only when a lab test asks, never in normal play.
/// </summary>
internal static class DamageWatchTestPatch
{
    private static Func<Character, bool> _watch;
    private static bool _applied;

    internal static int Hits { get; private set; }

    /// <summary>
    ///     Patches Character.RPC_Damage once; <paramref name="watch" /> says which creature's hits are logged (null =
    ///     none).
    /// </summary>
    internal static void Apply(Func<Character, bool> watch)
    {
        _watch = watch;
        Hits = 0;
        if (_applied)
        {
            if (RuleLog.Due("DamageWatchTestPatch.Apply:26", RuleLog.StatusSeconds))
            {
                ModLog.Every("DamageWatchTestPatch.Apply:26", RuleLog.StatusSeconds,
                    $"DamageWatchTestPatch.Apply: returns because _applied (line 26) - watch={RuleLog.Shown(watch)}, " +
                        $"_applied={RuleLog.Shown(_applied)}");
            }

            return;
        }

        var h = new Harmony("com.kydldev.GunPowdered.damagewatch");
        MethodInfo target = AccessTools.Method(typeof(Character), "RPC_Damage");
        h.Patch(target, new HarmonyMethod(typeof(DamageWatchTestPatch), nameof(Prefix)),
            new HarmonyMethod(typeof(DamageWatchTestPatch), nameof(Postfix)));
        _applied = true;
        ModLog.Info($"DamageWatchTestPatch: Character.RPC_Damage watched for the lab - watch={RuleLog.Shown(watch)}");
    }

    private static void Prefix(Character __instance, HitData hit)
    {
        if (_watch == null || hit == null || !_watch(__instance))
        {
            if (RuleLog.Due("DamageWatchTestPatch.Prefix:38", RuleLog.StatusSeconds))
            {
                ModLog.Every("DamageWatchTestPatch.Prefix:38", RuleLog.StatusSeconds,
                    "DamageWatchTestPatch.Prefix: returns because _watch == null || hit == null || " +
                        "!_watch(__instance) (line 38)");
            }

            return;
        }

        Hits++;
        HitData.DamageTypes d = hit.m_damage;
        ModLog.Info("DamageWatch: hit " + Hits + " on " + __instance.name + " at " + Time.time.ToString("0.000") +
                    " - blunt " + d.m_blunt.ToString("0.0") + " pierce " + d.m_pierce.ToString("0.0")
                    + " chop " + d.m_chop.ToString("0.0") + " pickaxe " + d.m_pickaxe.ToString("0.0") + " fire " +
                    d.m_fire.ToString("0.0") + ", backstab bonus " + hit.m_backstabBonus.ToString("0.0")
                    + ", staggering " + __instance.IsStaggering() + ", collider " +
                    (hit.m_hitCollider != null ? hit.m_hitCollider.name : "none") + ", health before " +
                    __instance.GetHealth().ToString("0.0"));
    }

    private static void Postfix(Character __instance, HitData hit)
    {
        if (_watch == null || hit == null || !_watch(__instance))
        {
            if (RuleLog.Due("DamageWatchTestPatch.Postfix:48", RuleLog.StatusSeconds))
            {
                ModLog.Every("DamageWatchTestPatch.Postfix:48", RuleLog.StatusSeconds,
                    "DamageWatchTestPatch.Postfix: returns because _watch == null || hit == null || " +
                        "!_watch(__instance) (line 48)");
            }

            return;
        }

        ModLog.Info("DamageWatch: " + __instance.name + " health after " + __instance.GetHealth().ToString("0.0"));
    }
}
