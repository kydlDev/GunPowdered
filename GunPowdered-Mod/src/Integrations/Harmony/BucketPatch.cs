// BucketPatch.cs - Using a held Bucket (the attack button) fills or empties it instead of swinging it (D-008)

// kydl:read-only-observer - Humanoid here is only the player who uses the item; no creature is moved, commanded or
// spawned

using System;
using GunPowdered.Core;
using GunPowdered.Features.Water.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>Using a held Bucket (the attack button) fills or empties it instead of swinging it (D-008).</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
internal static class BucketPatch
{
    [HarmonyPrefix]
    private static bool Prefix(Humanoid __instance, ref bool __result)
    {
        try
        {
            var player = __instance as Player;
            if (player == null || player != Player.m_localPlayer)
            {
                if (RuleLog.Due("BucketPatch.Prefix:19", RuleLog.StatusSeconds))
                {
                    ModLog.Every("BucketPatch.Prefix:19", RuleLog.StatusSeconds,
                        "BucketPatch.Prefix: returns true because player == null || player != Player.m_localPlayer " +
                            "(line 19)");
                }

                return true;
            }

            if (!BucketUse.Use(player, player.GetCurrentWeapon()))
            {
                if (RuleLog.Due("BucketPatch.Prefix:20", RuleLog.StatusSeconds))
                {
                    ModLog.Every("BucketPatch.Prefix:20", RuleLog.StatusSeconds,
                        $"BucketPatch.Prefix: returns true because !BucketUse.Use(player, player.GetCurrentWeapon()) " +
                            $"(line 20) - __instance={RuleLog.Shown(__instance)}, __result={RuleLog.Shown(__result)}");
                }

                return true;
            }

            __result = false;
            if (RuleLog.Due("BucketPatch.Prefix:22", RuleLog.StatusSeconds))
            {
                ModLog.Every("BucketPatch.Prefix:22", RuleLog.StatusSeconds,
                    $"BucketPatch.Prefix: returns false (line 22) - __instance={RuleLog.Shown(__instance)}, " +
                        $"__result={RuleLog.Shown(__result)}");
            }

            return false;
        }
        catch (NullReferenceException e)
        {
            ModLog.Warn("BucketPatch: NullReferenceException - an object it used is not set or was taken away - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            return true;
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("BucketPatch: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            return true;
        }
        catch (Exception e)
        {
            ModLog.Warn("BucketPatch: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            return true;
        }
    }
}
