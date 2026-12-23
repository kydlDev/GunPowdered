// CaveEntryPatch.cs - A player who uses a cave entrance (Teleport) to go IN triggers the cave's one-time ...

// kydl:read-only-observer - the teleport itself is the game's; the patch only notes that the local player went into a
// cave

using System;
using GunPowdered.Core;
using GunPowdered.Features.Guano.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>A player who uses a cave entrance (Teleport) to go IN triggers the cave's one-time guano placement
/// (D-033).</summary>
[HarmonyPatch(typeof(Teleport), nameof(Teleport.Interact))]
internal static class CaveEntryPatch
{
    [HarmonyPrefix]
    private static void Prefix(Humanoid character, ref bool __state)
    {
        if (RuleLog.Due("CaveEntryPatch.Prefix", RuleLog.StatusSeconds))
        {
            ModLog.Every("CaveEntryPatch.Prefix", RuleLog.StatusSeconds,
                $"CaveEntryPatch.Prefix(character={RuleLog.Shown(character)}, __state={RuleLog.Shown(__state)})");
        }

        __state = character != null && !character.InInterior(); // outside before the teleport = going in
    }

    [HarmonyPostfix]
    private static void Postfix(Teleport __instance, Humanoid character, bool __result, bool __state)
    {
        try
        {
            if (!__result || __instance.m_targetPoint == null)
            {
                if (RuleLog.Due("CaveEntryPatch.Postfix:24", RuleLog.StatusSeconds))
                {
                    ModLog.Every("CaveEntryPatch.Postfix:24", RuleLog.StatusSeconds,
                        "CaveEntryPatch.Postfix: returns because !__result || __instance.m_targetPoint == null (line " +
                            "24)");
                }

                return;
            }

            CaveEntryPlacer.OnEntered(character as Player, __instance.GetComponentInParent<Location>(),
                __instance.m_targetPoint.transform.position, __state);
        }
        catch (NullReferenceException e)
        {
            ModLog.Warn("CaveEntryPatch: NullReferenceException - an object it used is not set or was taken away - " +
                        e.GetType().FullName + " after a cave teleport: " + e.Message + " - no guano placed this " +
                        "time\n" + e.StackTrace);
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("CaveEntryPatch: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().FullName + " after a cave teleport: " + e.Message + " - no guano placed this " +
                        "time\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("CaveEntryPatch: " + e.GetType().FullName + " after a cave teleport: " + e.Message +
                        " - no guano placed this time" + "\n" + e.StackTrace);
        }
    }
}
