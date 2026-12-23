// WorldSpotsTestHooks.cs - User 2026-11-23: real cave / chamber / geyser / bone pile spots of the lab world ...

// kydl:read-only-observer - test-only: reads the world's placed locations near the user's spot list; changes nothing

using System.Linq;
using System;
using System.Collections.Generic;
using GunPowdered.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     User 2026-11-23: real cave / chamber / geyser / bone pile spots of the lab world (given as X, Z), so cave tests
///     use the world's own locations instead of generating caves next to an arena spot that moves
///     (enter-burial-chambers: 7 of 8 entrances). This survey checks each spot against the world's placed location list
///     (ZoneSystem location instances: name, position with ground height) and the world generator's height and biome.
/// </summary>
internal static class WorldSpotsTestHooks
{
    private const float SameSpotMetres = 20f;
    private const float SearchRadius = 40f;
    private const float SearchStep = 4f;
    private const float SearchRadiusSquare = 1600f;

    private static readonly (string kind, float x, float z)[] Spots =
    {
        // user 2026-11-23, seed TestWorld (the lab world; KydlFlat is the template name)
        ("Bone pile dry", -1398, 640), ("Bone pile dry", -1538, 764), ("Bone pile dry", -1288, 1209),
        ("Bone pile wet", -2423, -11), ("Bone pile wet", -4427, -1073), ("Bone pile wet", -4613, -1141),
        ("Bone pile wet", -4718, -1272),
        ("Bone pile wet", -3839, 497), ("Bone pile wet", -3827, 833), ("Bone pile wet", -3520, 884),
        ("Bone pile wet", -3506, 820),
        ("FireHole", -3575, 971), ("FireHole", -3573, 872), ("FireHole", -3271, -745), ("FireHole", -4415, -964),
        ("FireHole", -4532, -1176), ("FireHole", -4632, -1196), ("FireHole", -4607, -1281), ("FireHole", -1538, -2663),
        ("TrollCave", -2169, -2883), ("TrollCave", -1913, -3142), ("TrollCave", -2172, -3261),
        ("TrollCave", -1657, -3330),
        ("TrollCave", -1157, -4860), ("TrollCave", 133, -3646), ("TrollCave", 1032, -1145), ("TrollCave", -261, -827),
        ("Crypt", -575, 323), ("Crypt", -770, 117), ("Crypt", -1090, 327), ("Hildir_crypt", 2299, 5374),
        ("Crypt", -1015, 67), ("Crypt", -1082, -71), ("Crypt", -1223, 118), ("Crypt", -1410, 201),
        ("MountainCave", -1216, 960), ("MountainCave", -1408, 960), ("Hildir_cave", -1344, 832),
        ("MountainCave", -1344, 768),
        ("MountainCave", -1408, 1216), ("MountainCave", -1600, 768), ("MountainCave", -1728, 896),
        ("MountainCave", -1472, 384),
        ("Bat swamp", 2362, 2322), ("Bat swamp", 1911, -4386), ("Bat swamp", 2580, -4208)
    };

    // the location name a kind should match (bone piles and swamp areas are not locations: they never count)
    private static string Want(string kind)
    {
        string wantChoice;
        if (kind.StartsWith("Bone") || kind.StartsWith("Bat"))
        {
            wantChoice = "\u0000";
        }
        else if (kind == "Crypt")
        {
            wantChoice = "Crypt";
        }
        else
        {
            wantChoice = kind;
        }

        return wantChoice;
    }

    /// <summary>
    ///     Logs one line per spot ("WorldSpots: KIND (x, z): nearest location NAME at (x, y, z) D m away, generator
    ///     height H, biome B") and returns "world W seed S: N spots, M with the expected location within 20 m". Reads
    ///     only.
    /// </summary>
    [TestHook("GunPowdered.surveySpots")]
    private static string Survey()
    {
        var world = AccessTools.Field(typeof(ZNet), "m_world")?.GetValue(null) as World;
        string answer = world != null ? $"world {world.m_name} seed {world.m_seedName}: " : "no world: ";
        if (ZoneSystem.instance != null && WorldGenerator.instance != null)
        {
            var all = new List<ZoneSystem.LocationInstance>(ZoneSystem.instance.GetLocationList());
            int near = Spots.Count(s => HasLocation(all, s));
            answer += $"{Spots.Length} spots, {near} with the expected location within 20 m (of {all.Count} locations)";
        }
        else
        {
            answer += "no zone system";
        }

        ModLog.Info("WorldSpotsTestHooks.Survey: returns " + answer);
        return answer;
    }

    private static bool HasLocation(List<ZoneSystem.LocationInstance> all, (string kind, float x, float z) s)
    {
        var at = new Vector2(s.x, s.z);
        ZoneSystem.LocationInstance best = all
            .OrderBy(li => Vector2.Distance(new Vector2(li.m_position.x, li.m_position.z), at)).FirstOrDefault();
        float distance = Vector2.Distance(new Vector2(best.m_position.x, best.m_position.z), at);
        string name = best.m_location != null ? best.m_location.m_prefabName : "none";
        bool expected = distance <= SameSpotMetres &&
                        name.IndexOf(Want(s.kind), StringComparison.OrdinalIgnoreCase) >= 0;
        WorldGenerator wg = WorldGenerator.instance;
        ModLog.Info($"WorldSpots: {s.kind} ({s.x}, {s.z}): nearest location {name} {distance:0} m away, expected " +
                    $"{expected}, generator height {wg.GetHeight(s.x, s.z):0.0}, lowest within 40 m " +
                    $"{LowestAround(wg, s.x, s.z):0.0}, biome {wg.GetBiome(new Vector3(s.x, 0f, s.z))}");
        return expected;
    }

    /// <summary>The lowest generated ground within 40 m: below the water level (30 m) = water nearby.</summary>
    private static float LowestAround(WorldGenerator wg, float x, float z)
    {
        float low = float.MaxValue;
        for (float dx = -SearchRadius; dx <= SearchRadius; dx += SearchStep)
        {
            for (float dz = -SearchRadius; dz <= SearchRadius; dz += SearchStep)
            {
                if (dx * dx + dz * dz <= SearchRadiusSquare)
                {
                    low = Mathf.Min(low, wg.GetHeight(x + dx, z + dz));
                }
            }
        }

        ModLog.Verbose($"WorldSpotsTestHooks.LowestAround: ({x}, {z}), returns {low:0.0}");
        return low;
    }
}
