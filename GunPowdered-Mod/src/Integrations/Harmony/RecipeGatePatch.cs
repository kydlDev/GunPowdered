// RecipeGatePatch.cs - D-108: some recipes wait for a world key (the Deep North Dynamite Pack for ...

// kydl:read-only-observer - no creature is moved, commanded or spawned here; the patch only switches mod recipes on
// when their world key is set

using GunPowdered.Core;
using System;
using GunPowdered.Integrations.Items;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     D-108: some recipes wait for a world key (the Deep North Dynamite Pack for "defeated_fader"). The game only
///     discovers and lists enabled recipes (Player.UpdateKnownRecipesList, Player.GetAvailableRecipes), so right before
///     either the keyed recipes get the key's current state.
/// </summary>
[HarmonyPatch]
internal static class RecipeGatePatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(Player), "UpdateKnownRecipesList")]
    private static void BeforeDiscover()
    {
        if (RuleLog.Due("RecipeGatePatch.BeforeDiscover", RuleLog.StatusSeconds))
        {
            ModLog.Every("RecipeGatePatch.BeforeDiscover", RuleLog.StatusSeconds,
                $"RecipeGatePatch.BeforeDiscover: tick {System.Environment.TickCount}");
        }

        Refresh();
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Player), nameof(Player.GetAvailableRecipes))]
    private static void BeforeList()
    {
        if (RuleLog.Due("RecipeGatePatch.BeforeList", RuleLog.StatusSeconds))
        {
            ModLog.Every("RecipeGatePatch.BeforeList", RuleLog.StatusSeconds,
                $"RecipeGatePatch.BeforeList: tick {System.Environment.TickCount}");
        }

        Refresh();
    }

    private static void Refresh()
    {
        try
        {
            ItemRegistry.RefreshKeyed();
        }
        catch (NullReferenceException e)
        {
            ModLog.Warn("RecipeGatePatch: NullReferenceException - an object it used is not set or was taken away - " +
                        e.GetType().FullName + ": " + e.Message + " - keyed recipes keep their state" + "\n" +
                        e.StackTrace);
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("RecipeGatePatch: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().FullName + ": " + e.Message + " - keyed recipes keep their state" + "\n" +
                        e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("RecipeGatePatch: " + e.GetType().FullName + ": " + e.Message +
                        " - keyed recipes keep their state" + "\n" + e.StackTrace);
        }
    }
}
