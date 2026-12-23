// LocationMud.cs - puts Sulfurous Mud into a location the first time it appears near a player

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
///     Sulfurous Mud around geysers (FireHole) and in the water next to Draugr piles outside sunken crypts (D-015).
///     Cave guano (Troll caves, burial chambers, mountain caves) is placed when a player first goes in, by
///     CaveEntryPatch (D-033). The spots come from the location prefab, turned into this copy's position and rotation;
///     the mud goes in a moment later, when the rooms and the terrain have their colliders. LocationProxyMudPatch asks
///     for it (D-169).
/// </summary>
internal static class LocationMud
{
    private const string Geyser = "FireHole", SunkenCrypt = "SunkenCrypt", DraugrPile = "Spawner_DraugrPile";
    private const float SettleSeconds = 2f;

    /// <summary>
    ///     D-169: places the mod's mud for one location copy (geyser: around it; other locations except sunken crypts:
    ///     next to their Draugr piles, in water). Expected outcome: true when a placement was started.
    /// </summary>
    internal static bool Plan(ZoneSystem.ZoneLocation loc, int seed, Vector3 pos, Quaternion rot, string why)
    {
        string name = loc?.m_prefabName ?? "";
        bool on = ModSettings.FeatureOn(ModSettings.EnableSulfur);
        bool geyser = on && name == Geyser;
        bool hasPiles = on && !geyser && name.Length > 0 && !name.StartsWith(SunkenCrypt);
        List<Vector3> spots = hasPiles ? Spots(loc, pos, rot) : new List<Vector3>();
        bool started = geyser || spots.Count > 0;
        if (started)
        {
            Plugin.Instance.StartCoroutine(PlaceLater(name, geyser, pos, spots, seed));
        }

        ModLog.Verbose($"LocationMud.Plan: {name} at {pos:0} ({why}), {spots.Count} pile(s), returns {started}");
        return started;
    }

    // The Draugr piles of the location prefab, turned into world positions of this copy.
    private static List<Vector3> Spots(ZoneSystem.ZoneLocation loc, Vector3 pos, Quaternion rot)
    {
        var spots = new List<Vector3>();
        bool loaded = loc.m_prefab != null && loc.m_prefab.IsLoaded;
        if (loaded)
        {
            Transform root = loc.m_prefab.Asset.transform;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith(DraugrPile))
                {
                    spots.Add(pos + rot * root.InverseTransformPoint(t.position));
                }
            }
        }

        ModLog.Verbose($"LocationMud.Spots: {loc.m_prefabName}, prefab loaded {loaded}, returns {spots.Count} pile(s)");
        return spots;
    }

    private static IEnumerator PlaceLater(string name, bool geyser, Vector3 pos, List<Vector3> spots, int seed)
    {
        yield return new WaitForSeconds(SettleSeconds);
        Physics.SyncTransforms();
        try
        {
            if (geyser)
            {
                int placed = MudPlacer.AroundGeyser(pos, seed);
                ModLog.Decision("geyser mud", placed + " deposit(s)", "at " + pos.ToString("0") + ", seed " + seed);
            }
            else
            {
                int placed = 0;
                for (int n = 0; n < spots.Count; n++)
                {
                    placed += MudPlacer.NearPile(spots[n], seed + n);
                }

                ModLog.Decision("draugr pile mud", placed + " deposit(s)", name + ", " + spots.Count + " pile(s)");
            }
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn(
                "LocationMud.PlaceLater: MissingReferenceException - a destroyed Unity object was used - " +
                e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("LocationMud.PlaceLater: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
    }
}
