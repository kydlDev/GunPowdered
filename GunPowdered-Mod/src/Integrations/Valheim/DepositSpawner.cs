// DepositSpawner.cs - Puts deposit prefabs into the world (Bat Guano heaps, Sulfurous Mud). Only the machine ...

using System;
using System.Collections.Generic;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Integrations.Valheim;

/// <summary>
///     Puts deposit prefabs into the world (Bat Guano heaps, Sulfurous Mud). Only the machine that creates a location
///     or a dungeon calls this, so every deposit exists once; the deposit is a persistent network object like any
///     vanilla pickable. The amount it gives is stored in its ZDO ("gp_amount") so whichever client owns it later hands
///     out the same number.
/// </summary>
internal static class DepositSpawner
{
    internal const string KeyAmount = "gp_amount";
    private static readonly int FloorMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "terrain");

    /// <summary>Expected outcome: the new deposit, or null when the prefab is missing (the reason is logged).</summary>
    internal static GameObject Spawn(string prefabName, Vector3 position, int amount, int yawSeed)
    {
        try
        {
            GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefabName) : null;
            if (prefab == null)
            {
                ModLog.Warn("DepositSpawner: prefab " + prefabName + " is not registered");
                return null;
            }

            var yaw = Quaternion.Euler(0f, yawSeed * 47 % 360, 0f);
            GameObject go = Object.Instantiate(prefab, position, yaw);
            ZNetView view = go.GetComponent<ZNetView>();
            if (view != null && view.IsValid())
            {
                view.GetZDO().Set(KeyAmount, amount);
            }

            ModLog.Decision("deposit placed", prefabName + " x" + amount, "at " + position.ToString("0"));
            return go;
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("DepositSpawner.Spawn: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            return null;
        }
        catch (Exception e)
        {
            ModLog.Warn("DepositSpawner.Spawn: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            return null;
        }
    }

    /// <summary>
    ///     The floor under a point (looks 3 m up and 6 m down). Expected outcome: true when a floor was found.
    /// </summary>
    internal static bool Floor(Vector3 around, out Vector3 floor)
    {
        RaycastHit hit;
        bool found = Physics.Raycast(around + Vector3.up * 3f, Vector3.down, out hit, 9f, FloorMask,
            QueryTriggerInteraction.Ignore);
        floor = found ? hit.point : around;
        if (found)
        {
            if (RuleLog.Take("DepositSpawner.Floor:56", RuleLog.StatusSeconds))
            {
                ModLog.Every("DepositSpawner.Floor:56", RuleLog.StatusSeconds,
                    $"DepositSpawner.Floor: returns true because found (line 56) - around={RuleLog.Shown(around)}, " +
                    $"found={RuleLog.Shown(found)}");
            }

            return true;
        }

        bool terrain = TerrainFloor(around, out floor);
        ModLog.Verbose($"DepositSpawner.Floor: no collider, returns {terrain} from the terrain height");
        return terrain;
    }

    private static bool TerrainFloor(Vector3 around, out Vector3 floor)
    {
        // no collider hit: right after a location's terrain changes are applied the ground collider is rebuilt and a
        // ray finds nothing (lake ruin, run extra2b), so the terrain height itself is used when it lies in the same
        // window
        floor = around;
        float ground = float.NaN;
        bool loaded = ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(around, out ground);
        bool inWindow = loaded && ground <= around.y + 3f && ground >= around.y - 6f;
        if (inWindow)
        {
            floor = new Vector3(around.x, ground, around.z);
        }

        ModLog.Verbose("DepositSpawner: no collider under " + around.ToString("0.0") + ", terrain height "
                       + (loaded ? ground.ToString("0.0") : "not loaded") + (inWindow ? " used" : " not used"));
        bool floorResult = inWindow;
        if (RuleLog.Take("DepositSpawner.Floor:65", RuleLog.StatusSeconds))
        {
            ModLog.Every("DepositSpawner.Floor:65", RuleLog.StatusSeconds,
                $"DepositSpawner.Floor: returns {floorResult} (line 65)");
        }

        return floorResult;
    }

    /// <summary>A random point on the ring [minR, maxR] around the centre, from a seeded source of numbers.</summary>
    internal static Vector3 OnRing(Vector3 centre, float minR, float maxR, SeededRandom rng)
    {
        if (RuleLog.Take("DepositSpawner.OnRing", RuleLog.StatusSeconds))
        {
            ModLog.Every("DepositSpawner.OnRing", RuleLog.StatusSeconds,
                $"DepositSpawner.OnRing(centre={RuleLog.Shown(centre)}, minR={RuleLog.Shown(minR)}, " +
                $"maxR={RuleLog.Shown(maxR)}, rng={RuleLog.Shown(rng)})");
        }

        float angle = (float)(rng.NextDouble() * Math.PI * 2d);
        float r = minR + (float)rng.NextDouble() * (maxR - minR);
        Vector3 onRing = centre + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
        if (RuleLog.Take("DepositSpawner.OnRing:74", RuleLog.StatusSeconds))
        {
            ModLog.Every("DepositSpawner.OnRing:74", RuleLog.StatusSeconds,
                $"DepositSpawner.OnRing: returns {onRing} (line 74)");
        }

        return onRing;
    }

    /// <summary>
    ///     Picks the given number of distinct entries (or all when there are fewer) from a list, using the seeded
    ///     source.
    /// </summary>
    internal static List<T> Pick<T>(IList<T> source, int count, SeededRandom rng)
    {
        if (RuleLog.Take("DepositSpawner.Pick", RuleLog.StatusSeconds))
        {
            ModLog.Every("DepositSpawner.Pick", RuleLog.StatusSeconds,
                $"DepositSpawner.Pick(source={RuleLog.Shown(source)}, count={RuleLog.Shown(count)}, " +
                $"rng={RuleLog.Shown(rng)})");
        }

        var pool = new List<T>(source);
        var picked = new List<T>();
        while (picked.Count < count && pool.Count > 0)
        {
            int i = rng.Next(pool.Count);
            picked.Add(pool[i]);
            pool.RemoveAt(i);
        }

        List<T> pick = picked;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DepositSpawner.Pick: returns {pick} (line 89)");
        }

        return pick;
    }
}
