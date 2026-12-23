// DynamiteSetup.Prefabs.cs - DynamiteSetup, part 2 (G04 class size): the charge, sparkle, explosion and crater ...

using GunPowdered.Integrations.Valheim;
using System.Collections.Generic;
using System.Linq;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Dynamite.Infrastructure;

/// <summary>DynamiteSetup, part 2 (G04 class size): the charge, sparkle, explosion and crater prefabs and the hand
/// model.</summary>
internal static partial class DynamiteSetup
{
    private const float SmoothShare = 1.4f;
    private const float PaintShare = 1.5f;

    /// <summary>D-158: the child that holds the placed stick's sparkle (DynamiteCharge hides it once the fuse
    /// burns).</summary>
    internal const string SparkleName = "gp_sparkle";

    /// <summary>
    ///     D-158: the sparkle's colour, light red (user 2026-11-23: "if you can you could change its color to a light
    ///     red").
    /// </summary>
    internal static readonly Color SparkleColor = new(1f, 0.4f, 0.4f, 1f);

    /// <summary>Craters of other blasts (D-182: the grenade's) that are listed as terrain operations with the charges'
    /// own.</summary>
    private static readonly List<GameObject> ExtraCraters = new();

    private static GameObject MakeCharge(ChargeKind kind, GameObject item)
    {
        GameObject stick = KyPrefabs.CreateEmpty(kind.ChargeId, true);
        if (stick != null)
        {
            ZNetView nv = stick.GetComponent<ZNetView>();
            if (nv != null)
            {
                nv.m_persistent = true;
            }

            PrefabParts.RemoveAll<Collider>(stick);
            PrefabParts.RemoveAll<Renderer>(stick);
            PrefabParts.RemoveAll<MeshFilter>(stick);
            Bounds b = DynamiteLook.AddLook(stick, item.transform.Find("gp_model"));
            DynamiteLook.AddSparkle(stick, b);
            BoxCollider box = stick.AddComponent<BoxCollider>(); // for the hover and the use key
            box.center = b.center;
            box.size = Vector3.Max(b.size, new Vector3(0.12f, 0.12f, 0.12f));
            PrefabParts.SetLayer(stick, LayerMask.NameToLayer("piece_nonsolid"));
            stick.AddComponent<DynamiteCharge>().m_kindId = kind.ChargeId;
            KyPrefabs.Add(stick);
        }

        ModLog.Verbose($"DynamiteSetup.MakeCharge: {kind.ChargeId}, made {stick != null}");
        return stick;
    }

    private static GameObject MakeExplosion(ChargeKind kind)
    {
        if (KyPrefabs.Get(ExplosionBase) == null)
        {
            ModLog.Error("DynamiteSetup: no vanilla " + ExplosionBase + " - the " + kind.Name + " has no blast");
            return null;
        }

        GameObject clone = KyPrefabs.Clone(kind.ExplosionId, ExplosionBase);
        if (clone == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"DynamiteSetup.MakeExplosion: returns null because clone == null (line 93) - " +
                    $"kind={RuleLog.Shown(kind)}, clone={RuleLog.Shown(clone)}");
            }

            return null;
        }

        foreach (TerrainOp op in clone.GetComponentsInChildren<TerrainOp>(true))
        {
            Object.DestroyImmediate(op);
        }

        var child = new GameObject(CreatureChild);
        child.transform.SetParent(clone.transform, false);
        child.layer = clone.layer;
        child.AddComponent<Aoe>();
        if (!Mathf.Approximately(kind.ExplosionScale,
                1f)) // the pack's bang looks bigger; the Aoe reach is its radius, not the scale
        {
            foreach (Transform t in clone.transform)
            {
                if (t.name != CreatureChild)
                {
                    t.localScale *= kind.ExplosionScale;
                }
            }
        }

        KyPrefabs.Add(clone);
        GameObject makeExplosion = clone;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteSetup.MakeExplosion: returns {makeExplosion} (line 102)");
        }

        return makeExplosion;
    }

    /// <summary>
    ///     D-182: a crater prefab for another blast (the grenade), listed as a terrain operation like the charges'
    ///     craters. Expected outcome: the prefab (made once per id), or null when the game's crater base is missing.
    /// </summary>
    internal static GameObject OtherCrater(string id)
    {
        foreach (GameObject known in ExtraCraters)
        {
            if (known != null && known.name == id)
            {
                ModLog.Verbose($"DynamiteSetup.OtherCrater: {id} already made - returns it");
                return known;
            }
        }

        GameObject crater = MakeCrater(id);
        if (crater == null)
        {
            ModLog.Warn($"DynamiteSetup.OtherCrater: {id} could not be made - that blast digs no hole");
            return null;
        }

        ExtraCraters.Add(crater);
        bool listed = ObjectDB.instance != null && ListOne(ObjectDB.instance, crater);
        ModLog.Verbose(
            $"DynamiteSetup.OtherCrater: {id} made, listed as a terrain operation now {listed} (later ObjectDB " +
                $"rebuilds: DynamiteTerrainPatch)");
        return crater;
    }

    /// <summary>
    ///     Shapes a crater's terrain operation: a round hole <paramref name="radius" /> m wide and
    ///     <paramref name="depth" /> m deep, smoothed, the ground around painted bare. Expected outcome: true when the
    ///     prefab has a TerrainOp and carries the values.
    /// </summary>
    internal static bool ShapeCrater(GameObject crater, float radius, float depth)
    {
        TerrainOp dig = crater != null ? crater.GetComponent<TerrainOp>() : null;
        if (dig == null)
        {
            ModLog.Verbose(
                $"DynamiteSetup.ShapeCrater: returns false because there is no TerrainOp on " +
                    $"{(crater != null ? crater.name : "<none>")}");
            return false;
        }

        TerrainOp.Settings s = dig.m_settings;
        s.m_level = false;
        s.m_raise = true;
        s.m_raiseRadius = radius;
        s.m_raiseDelta = -depth;
        s.m_square = false; // round
        s.m_smooth = true;
        s.m_smoothRadius = radius * SmoothShare;
        s.m_paintCleared = true;
        s.m_paintType = TerrainModifier.PaintType.Dirt; // the burnt, bare ground around the hole
        s.m_paintRadius = radius * PaintShare;
        dig.m_settings = s; // the same object (Settings is a class); kept explicit
        bool shaped = Mathf.Approximately(s.m_raiseRadius, radius) && Mathf.Approximately(s.m_raiseDelta, -depth);
        if (RuleLog.Due("DynamiteSetup.ShapeCrater:" + crater.name, RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteSetup.ShapeCrater:" + crater.name, RuleLog.StatusSeconds,
                $"DynamiteSetup.ShapeCrater: {crater.name} radius {radius:0.##} m, depth {depth:0.##} m - returns " +
                    $"{shaped} (line 145)");
        }

        return shaped;
    }

    private static GameObject MakeCrater(string id)
    {
        if (KyPrefabs.Get(CraterBase) == null)
        {
            ModLog.Error("DynamiteSetup: no vanilla " + CraterBase + " - " + id + " digs no hole");
            return null;
        }

        GameObject clone = KyPrefabs.Clone(id, CraterBase);
        if (clone != null)
        {
            KyPrefabs.Add(clone);
        }

        GameObject makeCrater = clone;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteSetup.MakeCrater: returns {makeCrater} (line 110)");
        }

        return makeCrater;
    }

}
