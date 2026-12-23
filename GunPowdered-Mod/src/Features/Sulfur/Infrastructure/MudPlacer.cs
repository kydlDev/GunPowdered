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
        if (RuleLog.Due("MudPlacer.AroundGeyser", RuleLog.StatusSeconds))
        {
            ModLog.Every("MudPlacer.AroundGeyser", RuleLog.StatusSeconds,
                $"MudPlacer.AroundGeyser(centre={RuleLog.Shown(centre)}, seed={RuleLog.Shown(seed)})");
        }

        return Place(centre, seed, ModSettings.MudPerGeyser.Value, GeyserMin, GeyserMax, false);
    }

    /// <summary>Next to a Draugr pile: only where the water covers the ground. Expected outcome: deposits
    /// placed.</summary>
    internal static int NearPile(Vector3 centre, int seed)
    {
        if (RuleLog.Due("MudPlacer.NearPile", RuleLog.StatusSeconds))
        {
            ModLog.Every("MudPlacer.NearPile", RuleLog.StatusSeconds,
                $"MudPlacer.NearPile(centre={RuleLog.Shown(centre)}, seed={RuleLog.Shown(seed)})");
        }

        PilesSeen++;
        int place = Place(centre, seed, ModSettings.MudPerDraugrPile.Value, PileMin, PileMax, true);
        if (RuleLog.Due("MudPlacer.NearPile:34", RuleLog.StatusSeconds))
        {
            ModLog.Every("MudPlacer.NearPile:34", RuleLog.StatusSeconds,
                $"MudPlacer.NearPile: returns {place} (line 34)");
        }

        return place;
    }

    private static int Place(Vector3 centre, int seed, int count, float minR, float maxR, bool needWater)
    {
        var rng = new SeededRandom(seed ^ 0x3C6EF372);
        if (needWater)
        {
            int wetPlaced = PlaceInWater(centre, seed, count, minR, maxR, rng);
            if (RuleLog.Due("MudPlacer.Place:water", RuleLog.StatusSeconds))
            {
                ModLog.Every("MudPlacer.Place:water", RuleLog.StatusSeconds, "MudPlacer.Place: returns " + wetPlaced
                    + " (in water)");
            }

            return wetPlaced;
        }

        int placed = 0;
        for (int n = 0; n < count; n++)
        {
            for (int t = 0; t < Tries; t++)
            {
                Vector3 floor;
                Vector3 spot = DepositSpawner.OnRing(centre, minR, maxR, rng);
                if (!DepositSpawner.Floor(spot, out floor))
                {
                    ModLog.Verbose("MudPlacer: no floor within 3 m above / 6 m below " + spot.ToString("0.0") +
                                   " (centre " + centre.ToString("0.0") + ")");
                    if (RuleLog.Due("MudPlacer.Place:51", RuleLog.StatusSeconds))
                    {
                        ModLog.Every("MudPlacer.Place:51", RuleLog.StatusSeconds,
                            $"MudPlacer.Place: skips to the next item (continue) (line 51) - " +
                                $"centre={RuleLog.Shown(centre)}, seed={RuleLog.Shown(seed)}, " +
                                $"count={RuleLog.Shown(count)}, minR={RuleLog.Shown(minR)}, " +
                                $"maxR={RuleLog.Shown(maxR)}, needWater={RuleLog.Shown(needWater)}");
                    }

                    continue;
                }

                if (needWater && !UnderWater(floor))
                {
                    if (RuleLog.Due("MudPlacer.Place:53", RuleLog.StatusSeconds))
                    {
                        ModLog.Every("MudPlacer.Place:53", RuleLog.StatusSeconds,
                            "MudPlacer.Place: skips to the next item (continue) because needWater && " +
                                "!UnderWater(floor) (line 53)");
                    }

                    continue;
                }

                int amount = SulfurRules.Amount(SulfurSource.SulfurousMud, () => rng.NextDouble());
                if (DepositSpawner.Spawn(GunPowderedPrefabs.SulfurousMud, floor, amount, seed + n) != null)
                {
                    placed++;
                }

                if (RuleLog.Due("MudPlacer.Place:56", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MudPlacer.Place:56", RuleLog.StatusSeconds,
                        $"MudPlacer.Place: leaves the loop / case (break) (line 56) - " +
                            $"centre={RuleLog.Shown(centre)}, seed={RuleLog.Shown(seed)}, " +
                            $"count={RuleLog.Shown(count)}, minR={RuleLog.Shown(minR)}, maxR={RuleLog.Shown(maxR)}, " +
                            $"needWater={RuleLog.Shown(needWater)}");
                }

                break;
            }
        }

        int place = placed;
        if (RuleLog.Due("MudPlacer.Place:59", RuleLog.StatusSeconds))
        {
            ModLog.Every("MudPlacer.Place:59", RuleLog.StatusSeconds, $"MudPlacer.Place: returns {place} (line 59)");
        }

        return place;
    }

    /// <summary>
    ///     D-168 (lab a18spots3: 8 random tries per deposit hit dry ground 183 of 201 times - swamp ground lies just
    ///     above the water, so half the piles by water got no mud): scans the whole ring (every 1.5 m out, every 15
    ///     degrees), keeps every floor under water, and places the deposits on wet spots picked from those, at least 2
    ///     m apart. A pile with no water within the ring gets none (dry piles stay dry). Expected outcome: deposits
    ///     placed.
    /// </summary>
    private static int PlaceInWater(Vector3 centre, int seed, int count, float minR, float maxR, SeededRandom rng)
    {
        var wet = new List<Vector3>();
        int scanned = 0;
        for (float r = minR; r <= maxR + 0.01f; r += 1.5f)
        {
            for (int a = 0; a < 24; a++)
            {
                float rad = a * 15f * Mathf.Deg2Rad;
                Vector3 floor;
                scanned++;
                if (DepositSpawner.Floor(centre + new Vector3(Mathf.Cos(rad) * r, 0f, Mathf.Sin(rad) * r), out floor) &&
                    UnderWaterQuiet(floor))
                {
                    wet.Add(floor);
                }
            }
        }

        int placed = 0;
        var used = new List<Vector3>();
        for (int n = 0; n < count && wet.Count > 0; n++)
        {
            int pick = (int)(rng.NextDouble() * wet.Count) % wet.Count;
            Vector3 floor = wet[pick];
            wet.RemoveAt(pick);
            bool tooClose = false;
            foreach (Vector3 u in used)
            {
                if (Vector3.Distance(u, floor) < 2f)
                {
                    tooClose = true;
                    if (RuleLog.Due("MudPlacer.PlaceInWater:87", RuleLog.StatusSeconds))
                    {
                        ModLog.Every("MudPlacer.PlaceInWater:87", RuleLog.StatusSeconds,
                            $"MudPlacer.PlaceInWater: leaves the loop / case (break) because Vector3.Distance(u, " +
                                $"floor) < 2f (line 87) - centre={RuleLog.Shown(centre)}, " +
                                $"seed={RuleLog.Shown(seed)}, count={RuleLog.Shown(count)}, " +
                                $"minR={RuleLog.Shown(minR)}, maxR={RuleLog.Shown(maxR)}, rng={RuleLog.Shown(rng)}");
                    }

                    break;
                }
            }

            if (tooClose)
            {
                n--;
                if (RuleLog.Due("MudPlacer.PlaceInWater:88", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MudPlacer.PlaceInWater:88", RuleLog.StatusSeconds,
                        $"MudPlacer.PlaceInWater: skips to the next item (continue) because tooClose (line 88) - " +
                            $"centre={RuleLog.Shown(centre)}, seed={RuleLog.Shown(seed)}, " +
                            $"count={RuleLog.Shown(count)}, minR={RuleLog.Shown(minR)}, maxR={RuleLog.Shown(maxR)}, " +
                            $"rng={RuleLog.Shown(rng)}");
                }

                continue;
            }

            int amount = SulfurRules.Amount(SulfurSource.SulfurousMud, () => rng.NextDouble());
            if (DepositSpawner.Spawn(GunPowderedPrefabs.SulfurousMud, floor, amount, seed + n) != null)
            {
                placed++;
                used.Add(floor);
            }
        }

        ModLog.Verbose("MudPlacer: pile at " + centre.ToString("0.0") + ": " + scanned + " ring points scanned, " +
                       (wet.Count + used.Count) + " under water left/used - PlaceInWater returns " + placed + " (of " +
                       count + ")");
        int placeInWater = placed;
        if (RuleLog.Due("MudPlacer.PlaceInWater:93", RuleLog.StatusSeconds))
        {
            ModLog.Every("MudPlacer.PlaceInWater:93", RuleLog.StatusSeconds,
                $"MudPlacer.PlaceInWater: returns {placeInWater} (line 93)");
        }

        return placeInWater;
    }

    private static bool UnderWaterQuiet(Vector3 floor)
    {
        float sea = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : float.MinValue;
        bool under = Mathf.Max(Floating.GetLiquidLevel(floor, 1f, LiquidType.Water), sea) > floor.y + 0.1f;
        if (RuleLog.Due("MudPlacer.UnderWaterQuiet", RuleLog.StatusSeconds))
        {
            ModLog.Every("MudPlacer.UnderWaterQuiet", RuleLog.StatusSeconds,
                "MudPlacer.UnderWaterQuiet(floor=" + floor.ToString("0.0") + "): returns " + under +
                " (one ring point; the scan total is logged per pile)");
        }

        return under;
    }

    // the local water volume's level, or the world's sea level (lakes, rivers, the sea lie at it): at the test world's
    // lake shore the volume lookup alone found no water (bucket, run core3), so the same fallback is used here
    private static bool UnderWater(Vector3 floor)
    {
        float sea = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : float.MinValue;
        float surface = Mathf.Max(Floating.GetLiquidLevel(floor, 1f, LiquidType.Water), sea);
        bool under = surface > floor.y + 0.1f;
        ModLog.Verbose("MudPlacer: floor " + floor.ToString("0.0") + ", water surface " + surface.ToString("0.0") +
                       " -> under water " + under);
        bool underWater = under;
        if (RuleLog.Due("MudPlacer.UnderWater:112", RuleLog.StatusSeconds))
        {
            ModLog.Every("MudPlacer.UnderWater:112", RuleLog.StatusSeconds,
                $"MudPlacer.UnderWater: returns {underWater} (line 112)");
        }

        return underWater;
    }
}
