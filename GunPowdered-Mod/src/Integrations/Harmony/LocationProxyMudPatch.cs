// LocationProxyMudPatch.cs - asks for a location's mud when the location first appears near a player

using System;
using System.Collections;
using System.Collections.Generic;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Sulfur.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     D-169 (lab a18mud1: geysers and swamp graves whose zone was generated at the edge of the loaded area spawned in
///     Ghost mode and never got mud): the mud goes in when the location's proxy first shows the location near a player
///     - whatever mode generated its zone
///     - once per location (marker gp_mud_done on the proxy's ZDO), by the proxy's owner. A world that had the location
///     before the mod gets its mud on the first visit.
/// </summary>
[HarmonyPatch(typeof(LocationProxy), "SpawnLocation")]
internal static class LocationProxyMudPatch
{
    internal const string DoneKey = "gp_mud_done";

    private static readonly AccessTools.FieldRef<LocationProxy, ZNetView> View =
        AccessTools.FieldRefAccess<LocationProxy, ZNetView>("m_nview");

    // The proxy's ZDO keeps the location as the stable hash of its prefab name (what ZoneSystem stores in
    // ZDOVars.s_location).
    private static ZoneSystem.ZoneLocation ByHash(int hash)
    {
        ZoneSystem.ZoneLocation found = ZoneSystem.instance != null
            ? ZoneSystem.instance.m_locations.Find(l => l != null && (l.m_prefabName ?? "").GetStableHashCode() == hash)
            : null;
        if (RuleLog.Due("LocationProxyMudPatch.ByHash", RuleLog.StatusSeconds))
        {
            ModLog.Every("LocationProxyMudPatch.ByHash", RuleLog.StatusSeconds,
                $"LocationProxyMudPatch.ByHash: {hash}, returns {(found != null ? found.m_prefabName : "none")}");
        }

        return found;
    }

    [HarmonyPostfix]
    private static void Postfix(LocationProxy __instance, bool __result)
    {
        try
        {
            ZNetView nv = __instance != null ? View(__instance) : null;
            bool ours = __result && nv != null && nv.IsValid() && nv.IsOwner();
            bool open = ours && !nv.GetZDO().GetBool(DoneKey);
            if (open)
            {
                AskForMud(nv.GetZDO(), __instance.transform);
            }

            if (RuleLog.Due("LocationProxyMudPatch.Postfix", RuleLog.StatusSeconds))
            {
                ModLog.Every("LocationProxyMudPatch.Postfix", RuleLog.StatusSeconds,
                    $"LocationProxyMudPatch.Postfix: shown {__result}, shown here by its owner {ours}, mud open " +
                        $"{open}");
            }
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("LocationProxyMudPatch: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("LocationProxyMudPatch: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
    }

    /// <summary>Marks the location as done and starts the placement; without its prefab the next show tries
    /// again.</summary>
    private static void AskForMud(ZDO zdo, Transform place)
    {
        ZoneSystem.ZoneLocation loc = ByHash(zdo.GetInt(ZDOVars.s_location));
        bool ready = loc != null && loc.m_prefab != null && loc.m_prefab.IsLoaded;
        if (ready)
        {
            zdo.Set(DoneKey, true);
            LocationMud.Plan(loc, zdo.GetInt(ZDOVars.s_seed), place.position, place.rotation, "shown near a player");
        }

        ModLog.Verbose($"LocationProxyMudPatch.AskForMud: at {place.position:0}, location prefab ready {ready}");
    }
}
