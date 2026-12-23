// BatSwampPatch.cs - The swamp alternative areas where Bat_Swamp can spawn are the alt biome entry named ...

// kydl:read-only-observer - no creature is moved, commanded or spawned here; the patch only extends the vegetation list
// of one alt biome

using System;
using System.Collections.Generic;
using System.Linq;
using GunPowdered.Configuration;
using GunPowdered.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     The swamp alternative areas where Bat_Swamp can spawn are the alt biome entry named "Bat Swamp" (D-018). The
///     game places an alt biome's own vegetation list by itself, so the Bat Guano deposits are added to that list when
///     each world's ZoneSystem starts (once per list). The user's chance is per area; the game places per zone, so the
///     amount per zone is a Tunable (SwampGuanoPerZone) to tune in game (D-016).
/// </summary>
[HarmonyPatch(typeof(ZoneSystem), "Start")]
internal static class BatSwampPatch
{
    private const float LowestAltitude = 0.5f;
    private const float HighestAltitude = 1000f;
    private const float SteepestTilt = 35f;

    private const string AltName = "Bat Swamp";

    /// <summary>
    ///     Per ZoneSystem, not once per game: a new world load (logout + login, a relog) brings a fresh ZoneSystem with
    ///     fresh alt biome lists, and a static "done" flag left them without guano (G16 a9g16f: spawn-geysers red after
    ///     mobilecannon-relog).
    /// </summary>
    private static bool NeedsGuano(AltBiome alt)
    {
        bool needs = alt.m_name == AltName &&
                     !alt.m_addVegetation.Exists(v => v.m_name == GunPowderedPrefabs.GuanoDeposit);
        ModLog.Verbose($"BatSwampPatch.NeedsGuano: {alt.m_name}, returns {needs}");
        return needs;
    }

    private static ZoneSystem.ZoneVegetation Vegetation(GameObject deposit, Heightmap.Biome biome)
    {
        ModLog.Verbose($"BatSwampPatch.Vegetation: for {biome}, up to {ModSettings.SwampGuanoPerZone.Value} per zone");
        return new ZoneSystem.ZoneVegetation
        {
            m_name = GunPowderedPrefabs.GuanoDeposit,
            m_prefab = deposit,
            m_enable = true,
            m_min = 0f,
            m_max = ModSettings.SwampGuanoPerZone.Value,
            m_scaleMin = 1f,
            m_scaleMax = 1f,
            m_biome = biome,
            m_biomeArea = Heightmap.BiomeArea.Everything,
            m_blockCheck = true,
            m_minAltitude = LowestAltitude,
            m_maxAltitude = HighestAltitude,
            m_maxTilt = SteepestTilt,
            m_groupSizeMin = 1,
            m_groupSizeMax = 1
        };
    }

    [HarmonyPostfix]
    private static void Postfix(ZoneSystem __instance)
    {
        try
        {
            GameObject deposit = KyPrefabs.Get(GunPowderedPrefabs.GuanoDeposit);
            if (deposit != null)
            {
                List<AltBiome> open = __instance.m_altBiomeLists.SelectMany(list => list.m_alts).Where(NeedsGuano)
                    .ToList();
                open.ForEach(alt => alt.m_addVegetation.Add(Vegetation(deposit, alt.m_biome)));
                ModLog.Decision("bat swamp guano", open.Count + " vegetation entries added",
                    "per zone " + ModSettings.SwampGuanoPerZone.Value);
            }
            else
            {
                ModLog.Warn("BatSwampPatch: the prefab " + GunPowderedPrefabs.GuanoDeposit + " is not there yet");
            }
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("BatSwampPatch: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("BatSwampPatch: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
    }
}
