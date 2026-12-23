// CannonAttackPatch.cs - While the local player aims a mounted Hand Cannon, the attack button lights its fuse ...

// kydl:read-only-observer - only reads whether the local player aims a cannon; no creature is moved, commanded or
// spawned

using System;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     While the local player aims a mounted Hand Cannon, the attack button lights its fuse (torch in hand, D-053)
///     instead of swinging the torch. Everyone else's attacks are untouched.
/// </summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
internal static class CannonAttackPatch
{
    [HarmonyPrefix]
    private static bool Prefix(Humanoid __instance, ref bool __result)
    {
        try
        {
            if (__instance != Player.m_localPlayer || CannonAim.Current == null)
            {
                if (RuleLog.Due("CannonAttackPatch.Prefix:21", RuleLog.StatusSeconds))
                {
                    ModLog.Every("CannonAttackPatch.Prefix:21", RuleLog.StatusSeconds,
                        "CannonAttackPatch.Prefix: returns true because __instance != Player.m_localPlayer || " +
                            "CannonAim.Current == null (line 21)");
                }

                return true;
            }

            CannonAim.AttackPressed(Player.m_localPlayer);
            __result = false;
            if (RuleLog.Due("CannonAttackPatch.Prefix:24", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonAttackPatch.Prefix:24", RuleLog.StatusSeconds,
                    $"CannonAttackPatch.Prefix: returns false (line 24) - __instance={RuleLog.Shown(__instance)}, " +
                        $"__result={RuleLog.Shown(__result)}");
            }

            return false;
        }
        catch (NullReferenceException e)
        {
            ModLog.Warn(
                "CannonAttackPatch: NullReferenceException - an object it used is not set or was taken away - " +
                e.GetType().FullName + ": " + e.Message + " - the attack goes on as usual" + "\n" + e.StackTrace);
            return true;
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("CannonAttackPatch: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().FullName + ": " + e.Message + " - the attack goes on as usual" + "\n" +
                        e.StackTrace);
            return true;
        }
        catch (Exception e)
        {
            ModLog.Warn("CannonAttackPatch: " + e.GetType().FullName + ": " + e.Message +
                        " - the attack goes on as usual" + "\n" + e.StackTrace);
            return true;
        }
    }
}
