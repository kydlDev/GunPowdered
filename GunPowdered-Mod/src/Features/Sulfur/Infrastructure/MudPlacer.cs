// MudPlacer.cs - Places Sulfurous Mud deposits around a swamp geyser (FireHole) or in the water next to ...

using System.Collections.Generic;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Sulfur.Domain;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Sulfur.Infrastructure;

/// <summary>
///     Places Sulfurous Mud deposits around a swamp geyser (FireHole) or in the water next to a Draugr pile (D-015).
///     Each deposit gets its sulfur amount (1-3) now, so every client agrees on it.
/// </summary>
internal static class MudPlacer
{
    private const float RoundingRoom = 0.01f;
    private const float RingStep = 1.5f;
    private const int SpotsPerRing = 24;
    private const float ClosestToFloor = 2f;

    private const float
        GeyserMin = 3f,
        GeyserMax = 8f,
        PileMin = 3f,
        PileMax =
            // D-168: piles sit ~5 m inside a 15-20 m wide grave; its water often starts at the edge, past 10 m
            // (a18mud1)
            15f;

    private const int Tries = 8;

    /// <summary>How many Draugr piles asked for mud since the game started (read by the test hooks).</summary>
    internal static int PilesSeen { get; private set; }

    /// <summary>Around a geyser: on dry or wet ground, any floor. Expected outcome: deposits placed.</summary>
    internal static int AroundGeyser(Vector3 centre, int seed)
    {
        if (RuleLog.Take("MudPlacer.AroundGeyser", RuleLog.StatusSeconds))
        {
            ModLog.Every("MudPlacer.AroundGeyser", RuleLog.StatusSeconds,
                $"MudPlacer.AroundGeyser(centre={RuleLog.Shown(centre)}, seed={RuleLog.Shown(seed)})");
        }

        return Place(centre, seed, ModSettings.MudPerGeyser.Value, GeyserMin, GeyserMax, false);
    }

    /// <summary>
    ///     Next to a Draugr pile: only where the water covers the ground. Expected outcome: deposits placed.
    /// </summary>
    internal static int NearPile(Vector3 centre, int seed)
    {
        if (RuleLog.Take("MudPlacer.NearPile", RuleLog.StatusSeconds))
        {
            ModLog.Every("MudPlacer.NearPile", RuleLog.StatusSeconds,
                $"MudPlacer.NearPile(centre={RuleLog.Shown(centre)}, seed={RuleLog.Shown(seed)})");
        }

        PilesSeen++;
        int place = Place(centre, seed, ModSettings.MudPerDraugrPile.Value, PileMin, PileMax, true);
        if (RuleLog.Take("MudPlacer.NearPile:34", RuleLog.StatusSeconds))
        {
            ModLog.Every("MudPlacer.NearPile:34", RuleLog.StatusSeconds,
                $"MudPlacer.NearPile: returns {place} (line 34)");
        }

        return place;
    }

    private static int Place(Vector3 centre, int seed, int count, float minR, float maxR, bool needWater)
    {
        var rng = new SeededRandom(seed ^ 0x3C6EF372);
        int placed = 0;
        if (needWater)
        {
            placed = PlaceInWater(centre, seed, count, minR, maxR, rng);
        }
        else
        {
            for (int n = 0; n < count; n++)
            {
                bool found = FloorOnRing(centre, minR, maxR, rng, out Vector3 floor);
                placed += found && Spawn(floor, seed + n, rng) ? 1 : 0;
            }
        }

        ModLog.Verbose($"MudPlacer.Place: at {centre:0.0}, wanted {count}, in water {needWater}, returns {placed}");
        return placed;
    }

    /// <summary>A random spot of the ring that has a floor, in at most <see cref="Tries" /> tries.</summary>
    private static bool FloorOnRing(Vector3 centre, float minR, float maxR, SeededRandom rng, out Vector3 floor)
    {
        bool found = false;
        int tries = 0;
        floor = centre;
        while (!found && tries < Tries)
        {
            tries++;
            found = DepositSpawner.Floor(DepositSpawner.OnRing(centre, minR, maxR, rng), out floor);
        }

        ModLog.Verbose($"MudPlacer.FloorOnRing: centre {centre:0.0}, {tries} tries, returns {found} at {floor:0.0}");
        return found;
    }

    private static bool Spawn(Vector3 floor, int seed, SeededRandom rng)
    {
        int amount = SulfurRules.Amount(SulfurSource.SulfurousMud, () => rng.NextDouble());
        bool spawned = DepositSpawner.Spawn(GunPowderedPrefabs.SulfurousMud, floor, amount, seed) != null;
        ModLog.Verbose($"MudPlacer.Spawn: {amount} sulfur at {floor:0.0}, returns {spawned}");
        return spawned;
    }

    /// <summary>
    ///     D-168 (lab a18spots3: 8 random tries per deposit hit dry ground 183 of 201 times - swamp ground lies just
    ///     above the water, so half the piles by water got no mud): places the deposits on wet spots of the ring, at
    ///     least 2 m apart. A pile with no water within the ring gets none (dry piles stay dry). Expected outcome:
    ///     deposits placed.
    /// </summary>
    private static int PlaceInWater(Vector3 centre, int seed, int count, float minR, float maxR, SeededRandom rng)
    {
        List<Vector3> wet = WetSpots(centre, minR, maxR);
        int found = wet.Count;
        var used = new List<Vector3>();
        int n = 0;
        while (n < count && wet.Count > 0)
        {
            int pick = (int)(rng.NextDouble() * wet.Count) % wet.Count;
            Vector3 floor = wet[pick];
            wet.RemoveAt(pick);
            if (used.TrueForAll(u => Vector3.Distance(u, floor) >= ClosestToFloor))
            {
                if (Spawn(floor, seed + n, rng))
                {
                    used.Add(floor);
                }

                n++;
            }
        }

        ModLog.Verbose($"MudPlacer.PlaceInWater: pile at {centre:0.0}, {found} ring points under water, returns " +
                       $"{used.Count} of {count}");
        return used.Count;
    }

    /// <summary>Scans the whole ring (every 1.5 m out, every 15 degrees) for floors under water.</summary>
    private static List<Vector3> WetSpots(Vector3 centre, float minR, float maxR)
    {
        var wet = new List<Vector3>();
        int scanned = 0;
        for (float r = minR; r <= maxR + RoundingRoom; r += RingStep)
        {
            for (int a = 0; a < SpotsPerRing; a++)
            {
                float rad = a * 15f * Mathf.Deg2Rad;
                var step = new Vector3(Mathf.Cos(rad) * r, 0f, Mathf.Sin(rad) * r);
                scanned++;
                if (DepositSpawner.Floor(centre + step, out Vector3 floor) && UnderWater(floor))
                {
                    wet.Add(floor);
                }
            }
        }

        ModLog.Verbose($"MudPlacer.WetSpots: {scanned} ring points scanned, returns {wet.Count} under water");
        return wet;
    }

    /// <summary>
    ///     The local water volume's level, or the world's sea level (lakes, rivers, the sea lie at it): at the test
    ///     world's lake shore the volume lookup alone found no water (bucket, run core3), so the same fallback is used
    ///     here.
    /// </summary>
    private static bool UnderWater(Vector3 floor)
    {
        float sea = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : float.MinValue;
        bool under = Mathf.Max(Floating.GetLiquidLevel(floor, 1f, LiquidType.Water), sea) > floor.y + 0.1f;
        if (RuleLog.Take("MudPlacer.UnderWater", RuleLog.StatusSeconds))
        {
            ModLog.Every("MudPlacer.UnderWater", RuleLog.StatusSeconds,
                $"MudPlacer.UnderWater: floor {floor:0.0}, returns {under} (one ring point; the total is logged)");
        }

        return under;
    }
}
