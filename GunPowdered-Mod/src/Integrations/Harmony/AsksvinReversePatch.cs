// AsksvinReversePatch.cs - D-144: the animal's owner drives an Asksvin that backs up (rider's S) or is led by the ...

// kydl:read-only-observer - D-144: an Asksvin backed up by its rider or led by the chest rope; every other creature and
// the game's own riding are unchanged

using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     D-144: the animal's owner drives an Asksvin that backs up (rider's S) or is led by the chest rope instead of its
///     AI for that step.
/// </summary>
[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
internal static class AsksvinReverseAiPatch
{
    [HarmonyPrefix]
    private static bool Prefix(MonsterAI __instance, float dt, ref bool __result)
    {
        if (RuleLog.Due("AsksvinReverseAiPatch.Prefix:in", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverseAiPatch.Prefix:in", RuleLog.StatusSeconds,
                "AsksvinReverseAiPatch.Prefix(" + RuleLog.Shown(__instance) + ")");
        }

        var r = AsksvinReverse.Of(__instance);
        if (r == null || !r.Drive(dt))
        {
            if (RuleLog.Due("AsksvinReverseAiPatch.Prefix:18", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinReverseAiPatch.Prefix:18", RuleLog.StatusSeconds,
                    $"AsksvinReverseAiPatch.Prefix: returns true because r == null || !r.Drive(dt) (line 18) - " +
                        $"__instance={RuleLog.Shown(__instance)}, dt={RuleLog.Shown(dt)}, " +
                        $"__result={RuleLog.Shown(__result)}, r={RuleLog.Shown(r)}");
            }

            return true;
        }

        __result = true;
        if (RuleLog.Due("AsksvinReverseAiPatch.Prefix", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverseAiPatch.Prefix", RuleLog.StatusSeconds,
                "AsksvinReverseAiPatch.Prefix: " + __instance.name +
                " driven by AsksvinReverse - returns false (AI skipped)");
        }

        return false;
    }
}

/// <summary>
///     D-144: the rider's S (and A / D while backing) reach the ridden Asksvin's owner; the game's own controls still
///     run.
/// </summary>
[HarmonyPatch(typeof(Sadle), nameof(Sadle.ApplyControlls))]
internal static class AsksvinReverseRidePatch
{
    [HarmonyPrefix]
    private static void Prefix(Sadle __instance, Vector3 moveDir, bool run)
    {
        if (RuleLog.Due("AsksvinReverseRidePatch.Prefix:in", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverseRidePatch.Prefix:in", RuleLog.StatusSeconds,
                "AsksvinReverseRidePatch.Prefix(moveDir=" + RuleLog.Shown(moveDir) + ", run=" + run + ")");
        }

        AsksvinReverse r = __instance != null ? __instance.GetComponentInParent<AsksvinReverse>() : null;
        if (r != null)
        {
            r.RiderInput(moveDir, run);
        }

        if (RuleLog.Due("AsksvinReverseRidePatch.Prefix", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverseRidePatch.Prefix", RuleLog.StatusSeconds,
                "AsksvinReverseRidePatch.Prefix: Asksvin " + (r != null) + " - returns");
        }
    }
}

/// <summary>
///     D-144: a backing Asksvin keeps facing ahead (the game turns every creature towards where it moves, which would
///     turn it round).
/// </summary>
[HarmonyPatch(typeof(Character), "UpdateRotation")]
internal static class AsksvinReverseTurnPatch
{
    [HarmonyPrefix]
    private static void Prefix(Character __instance, out Vector3 __state)
    {
        if (RuleLog.Due("AsksvinReverseTurnPatch.Prefix", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverseTurnPatch.Prefix", RuleLog.StatusSeconds,
                "AsksvinReverseTurnPatch.Prefix(backing " + AsksvinReverse.Backing.Count + ")");
        }

        __state = Vector3.zero;
        if (AsksvinReverse.Backing.Count == 0 || !AsksvinReverse.Backing.Contains(__instance))
        {
            if (RuleLog.Due("AsksvinReverseTurnPatch.Prefix:46", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinReverseTurnPatch.Prefix:46", RuleLog.StatusSeconds,
                    "AsksvinReverseTurnPatch.Prefix: returns because AsksvinReverse.Backing.Count == 0 || " +
                        "!AsksvinReverse.Backing.Contains(__instance) (line 46)");
            }

            return;
        }

        __state = AsksvinReverse.MoveDir(__instance);
        AsksvinReverse.MoveDir(__instance) = Vector3.zero; // the turn then follows the look direction (straight ahead)
    }

    [HarmonyPostfix]
    private static void Postfix(Character __instance, Vector3 __state)
    {
        if (RuleLog.Due("AsksvinReverseTurnPatch.Postfix", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverseTurnPatch.Postfix", RuleLog.StatusSeconds,
                "AsksvinReverseTurnPatch.Postfix(restore " + (__state != Vector3.zero) + ")");
        }

        if (__state != Vector3.zero)
        {
            AsksvinReverse.MoveDir(__instance) = __state;
        }
    }
}
