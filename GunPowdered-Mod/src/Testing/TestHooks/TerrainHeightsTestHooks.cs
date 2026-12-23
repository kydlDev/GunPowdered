// TerrainHeightsTestHooks.cs - D-175 (user 2026-11-24: "world tearing, blue spots showing up in between green land ...

// kydl:read-only-observer - test-only: reads ground heights around the player; changes nothing in the world

using System.Linq;
using System.Collections.Generic;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     D-175 (user 2026-11-24: "world tearing, blue spots showing up in between green land masses"): after the relog
///     tests KydlCore's terrain restore wrote one zone's levelling into another, so the lab world showed hills, holes,
///     floating slabs and torn edges - and no test noticed. These hooks make the ground itself the evidence:
///     <see cref="Mark" /> remembers the ground height on a 4 m grid within 100 m of the player (keyed by world
///     position, so a relog does not matter), <see cref="Same" /> compares the ground with those marks.
/// </summary>
internal static class TerrainHeightsTestHooks
{
    private const float Radius = 100f, Step = 4f, Tolerance = 0.05f;
    private static readonly Dictionary<Vector2Int, float> Marked = new();

    /// <summary>Expected outcome: "marked N ground heights within 100 m". Fails with "no player" before the world is
    /// loaded.</summary>
    [TestHook("GunPowdered.terrainHeightsMark")]
    private static string Mark()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("TerrainHeightsTestHooks.Mark()");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("TerrainHeightsTestHooks.Mark: returns \"no player\" because p == null (line 26)");
            }

            return "no player";
        }

        Marked.Clear();
        Vector3 c = p.transform.position;
        int notLoaded = 0;
        for (float dx = -Radius; dx <= Radius; dx += Step)
        {
            for (float dz = -Radius; dz <= Radius; dz += Step)
            {
                if (dx * dx + dz * dz <= Radius * Radius)
                {
                    notLoaded += MarkPoint(c.x + dx, c.z + dz) ? 0 : 1;
                }
            }
        }

        string r = "marked " + Marked.Count + " ground heights within " + Radius.ToString("0") + " m of (" +
                   c.x.ToString("0") + ", " + c.z.ToString("0") + "), " + notLoaded + " not loaded";
        ModLog.Info("TerrainHeights: " + r);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("TerrainHeightsTestHooks.Mark: returns " + r + " (line 40)");
        }

        return r;
    }

    private static bool MarkPoint(float x, float z)
    {
        var key = new Vector2Int(Mathf.RoundToInt(x), Mathf.RoundToInt(z));
        bool loaded = Heightmap.GetHeight(new Vector3(key.x, 0f, key.y), out float h);
        if (loaded)
        {
            Marked[key] = h;
        }

        if (RuleLog.Due("TerrainHeightsTestHooks.MarkPoint", RuleLog.StatusSeconds))
        {
            ModLog.Every("TerrainHeightsTestHooks.MarkPoint", RuleLog.StatusSeconds,
                $"TerrainHeightsTestHooks.MarkPoint: ({key.x}, {key.y}), height {h:0.00}, returns {loaded}");
        }

        return loaded;
    }

    /// <summary>
    ///     Expected outcome: "same as marked (N points, largest change X m)". Otherwise "DIFFERS: K of N points moved
    ///     more than 0.05 m (largest D m at (x, z): was A, now B), M not loaded" - the first numbers name where to look
    ///     on a picture; "nothing marked" when <see cref="Mark" /> did not run.
    /// </summary>
    [TestHook("GunPowdered.terrainHeightsSame")]
    private static string Same()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("TerrainHeightsTestHooks.Same()");
        }

        if (Marked.Count == 0)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "TerrainHeightsTestHooks.Same: returns \"nothing marked\" because Marked.Count == 0 (line 52)");
            }

            return "nothing marked";
        }

        List<HeightChange> points = Marked.Select(kv => ChangeAt(kv.Key, kv.Value)).ToList();
        int notLoaded = points.Count(c => !c.Loaded), moved = points.Count(c => c.Metres > Tolerance);
        HeightChange most = points.OrderByDescending(c => c.Metres).First();
        float largest = most.Metres, was = most.Was, now = most.Now;
        Vector2Int where = most.Where;
        string r = moved == 0 && notLoaded == 0
            ? "same as marked (" + Marked.Count + " points, largest change " + largest.ToString("0.000") + " m)"
            : "DIFFERS: " + moved + " of " + Marked.Count + " points moved more than " + Tolerance + " m (largest " +
              largest.ToString("0.00") + " m at (" + where.x + ", " + where.y + "): was " + was.ToString("0.00") +
              ", now " + now.ToString("0.00") + "), " + notLoaded + " not loaded";
        ModLog.Info("TerrainHeights: " + r);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("TerrainHeightsTestHooks.Same: returns " + r + " (line 68)");
        }

        return r;
    }

    private static HeightChange ChangeAt(Vector2Int where, float was)
    {
        bool loaded = Heightmap.GetHeight(new Vector3(where.x, 0f, where.y), out float now);
        var change = new HeightChange(where, was, now, loaded, loaded ? Mathf.Abs(now - was) : 0f);
        if (RuleLog.Due("TerrainHeightsTestHooks.ChangeAt", RuleLog.StatusSeconds))
        {
            ModLog.Every("TerrainHeightsTestHooks.ChangeAt", RuleLog.StatusSeconds,
                $"TerrainHeightsTestHooks.ChangeAt: returns {change}");
        }

        return change;
    }

    private record struct HeightChange(Vector2Int Where, float Was, float Now, bool Loaded, float Metres);
}
