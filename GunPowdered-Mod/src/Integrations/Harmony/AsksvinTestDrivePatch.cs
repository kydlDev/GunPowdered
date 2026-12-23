// AsksvinTestDrivePatch.cs - The straight drive of the TestLab slope test (D-124, Agent-9): the Asksvin's ...

// kydl:read-only-observer - TEST ONLY: patched in at run time by the lab hook asksvinDriveTo; steers only the lab's own
// Asksvin during a drive, every other creature keeps the game's AI

using System;
using GunPowdered.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     The straight drive of the TestLab slope test (D-124, Agent-9): the Asksvin's pathfinder found no way down the
///     template cliff in 2 of 3 runs, so the test steers it in a straight line. Not a [HarmonyPatch] class on purpose:
///     it is applied only when a lab test asks (AsksvinTowTestHooks.DriveTo), never in normal play. Moved here from the
///     test hooks by Claude-Agent-10 (MIGRATION_DECISIONS A5: Harmony patches live in Integrations/Harmony).
/// </summary>
internal static class AsksvinTestDrivePatch
{
    private const float ArrivedMetres = 2f;

    private static Func<MonsterAI, Vector3?> _target;
    private static bool _applied;

    /// <summary>
    ///     Patches MonsterAI.UpdateAI once; <paramref name="target" /> answers where a creature is driven (null = the
    ///     game's AI runs).
    /// </summary>
    internal static void Apply(Func<MonsterAI, Vector3?> target)
    {
        _target = target;
        if (_applied)
        {
            if (RuleLog.Due("AsksvinTestDrivePatch.Apply:24", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinTestDrivePatch.Apply:24", RuleLog.StatusSeconds,
                    $"AsksvinTestDrivePatch.Apply: returns because _applied (line 24) - " +
                        $"target={RuleLog.Shown(target)}, _applied={RuleLog.Shown(_applied)}");
            }

            return;
        }

        var h = new Harmony("com.kydldev.GunPowdered.testdrive");
        h.Patch(AccessTools.Method(typeof(MonsterAI), nameof(MonsterAI.UpdateAI)),
            new HarmonyMethod(typeof(AsksvinTestDrivePatch), nameof(Prefix)));
        _applied = true;
        ModLog.Info($"AsksvinTestDrivePatch: MonsterAI.UpdateAI patched for the lab's straight drive - " +
            $"target={RuleLog.Shown(target)}");
    }

    private static bool Prefix(MonsterAI __instance, ref bool __result)
    {
        if (RuleLog.Due("AsksvinTestDrivePatch.Prefix", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTestDrivePatch.Prefix", RuleLog.StatusSeconds,
                $"AsksvinTestDrivePatch.Prefix(__instance={RuleLog.Shown(__instance)}, " +
                    $"__result={RuleLog.Shown(__result)})");
        }

        Vector3? to = _target != null ? _target(__instance) : null;
        if (to == null)
        {
            if (RuleLog.Due("AsksvinTestDrivePatch.Prefix:35", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinTestDrivePatch.Prefix:35", RuleLog.StatusSeconds,
                    $"AsksvinTestDrivePatch.Prefix: returns true because to == null (line 35) - " +
                        $"__instance={RuleLog.Shown(__instance)}, __result={RuleLog.Shown(__result)}, " +
                        $"to={RuleLog.Shown(to)}");
            }

            return true;
        }

        Vector3 d = to.Value - __instance.transform.position;
        d.y = 0f;
        if (d.magnitude < ArrivedMetres)
        {
            __instance.StopMoving();
        }
        else
        {
            __instance.MoveTowards(d.normalized, true);
        }

        __result = true;
        if (RuleLog.Due("AsksvinTestDrivePatch.Prefix:41", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTestDrivePatch.Prefix:41", RuleLog.StatusSeconds,
                $"AsksvinTestDrivePatch.Prefix: returns false (line 41) - __instance={RuleLog.Shown(__instance)}, " +
                    $"__result={RuleLog.Shown(__result)}");
        }

        return false;
    }
}
