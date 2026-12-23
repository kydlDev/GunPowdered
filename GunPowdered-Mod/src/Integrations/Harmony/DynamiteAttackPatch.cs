// DynamiteAttackPatch.cs - With Dynamite in hand, the local player's attack button sets one stick down on the ...

// kydl:read-only-observer - Humanoid here is only the local player who sets dynamite down; no creature is moved,
// commanded or spawned

using System;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Domain;
using GunPowdered.Features.Dynamite.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     With Dynamite in hand, the local player's attack button sets one stick down on the ground in front of them
///     (D-100) instead of swinging it; the secondary attack does nothing. Every other item and every other character
///     attacks as usual.
/// </summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
internal static class DynamiteAttackPatch
{
    /// <summary>
    ///     When the local player last set a charge down (D-183: the press that set the last one down must not become a
    ///     punch).
    /// </summary>
    private static float _placedAt = -100f;

    private static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> RightItem =
        AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_rightItem");

    private static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> LeftItem =
        AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_leftItem");

    [HarmonyPrefix]
    private static bool Prefix(Humanoid __instance, bool secondaryAttack, ref bool __result)
    {
        try
        {
            var player = __instance as Player;
            bool mine = player != null && player == Player.m_localPlayer;
            bool held = mine && DynamiteSetup.Held(player) != null;
            bool swallowed = mine && !held && SwallowsPunch(player);
            if (held && !secondaryAttack)
            {
                DynamiteSetup.Place(player);
                _placedAt = Time.time;
            }

            bool ours = held || swallowed;
            __result = !ours && __result;
            if (RuleLog.Due("DynamiteAttackPatch.Prefix", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteAttackPatch.Prefix", RuleLog.StatusSeconds,
                    $"DynamiteAttackPatch.Prefix: a charge in hand {held}, punch swallowed {swallowed}");
            }

            return !ours;
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("DynamiteAttackPatch: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().FullName + ": " + e.Message + " - the attack goes on as usual" + "\n" +
                        e.StackTrace);
            return true;
        }
        catch (Exception e)
        {
            ModLog.Warn("DynamiteAttackPatch: " + e.GetType().FullName + ": " + e.Message +
                        " - the attack goes on as usual" + "\n" + e.StackTrace);
            return true;
        }
    }

    /// <summary>D-183: no punch with the hands that just set a charge down.</summary>
    private static bool SwallowsPunch(Player player)
    {
        float since = Time.time - _placedAt;
        bool swallows = DynamiteRules.SwallowsPunch(since, RightItem(player) == null && LeftItem(player) == null);
        if (swallows)
        {
            ModLog.Decision("attack after setting a charge down", "swallowed",
                $"empty hands {since:0.00} s after the charge was set down - no punch (D-183)");
        }

        ModLog.Verbose($"DynamiteAttackPatch.SwallowsPunch: returns {swallows}");
        return swallows;
    }
}
