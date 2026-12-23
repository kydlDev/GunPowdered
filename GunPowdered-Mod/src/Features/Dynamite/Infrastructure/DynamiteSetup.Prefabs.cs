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
            Bounds b = AddLook(stick, item.transform.Find("gp_model"));
            AddSparkle(stick, b);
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

    /// <summary>Puts a copy of the item's model on the stick; returns its size in the stick's space.</summary>
    private static Bounds AddLook(GameObject stick, Transform model)
    {
        var b = new Bounds(Vector3.up * 0.15f, new Vector3(0.1f, 0.3f, 0.1f));
        if (model != null)
        {
            GameObject look = Object.Instantiate(model.gameObject, stick.transform);
            look.name = "gp_model";
            look.transform.localPosition = Vector3.zero;
            look.transform.localRotation = Quaternion.identity;
            PrefabParts.RemoveAll<Collider>(look);
            PrefabParts.RemoveAll<Rigidbody>(look);
            if (ShowAll(look, out Bounds shown))
            {
                b = new Bounds(stick.transform.InverseTransformPoint(shown.center), shown.size);
            }
        }

        ModLog.Verbose($"DynamiteSetup.AddLook: {stick.name}, model there {model != null}, size {b.size:0.00}");
        return b;
    }

    /// <summary>Switches every renderer on; true with their bounds in the world when there is one.</summary>
    private static bool ShowAll(GameObject look, out Bounds bounds)
    {
        Renderer[] renderers = look.GetComponentsInChildren<Renderer>(true);
        bounds = renderers.Length > 0 ? renderers[0].bounds : default;
        foreach (Renderer r in renderers)
        {
            r.enabled = true;
            bounds.Encapsulate(r.bounds);
        }

        ModLog.Verbose($"DynamiteSetup.ShowAll: {look.name}, {renderers.Length} renderer(s)");
        return renderers.Length > 0;
    }

    /// <summary>
    ///     D-158 (user 2026-11-23: "add the sparkling effect, that dropped items have, to the placed dynamite ... so
    ///     the player can better identify where the dynamite has been placed"): the game's dropped-item sparkle is a
    ///     particle system on every item prefab's root (Wood.prefab, Coins.prefab ...). A copy of the Wood one, without
    ///     anything else of the item, goes on the placed stick, light red. Expected outcome: true when the sparkle was
    ///     added.
    /// </summary>
    private static bool AddSparkle(GameObject stick, Bounds bounds)
    {
        GameObject wood = KyPrefabs.Asset<GameObject>("Wood");
        bool there = wood != null && wood.GetComponent<ParticleSystem>() != null;
        if (there)
        {
            // the charge prefab lies under the inactive prefab root (KyPrefabs), so the copy's game scripts (ItemDrop,
            // ZNetView ...) never wake up before they go
            GameObject sparkle = Object.Instantiate(wood, stick.transform);
            sparkle.name = SparkleName;
            KeepOnlyParticles(sparkle);
            sparkle.transform.localPosition = bounds.center;
            sparkle.transform.localRotation = Quaternion.identity;
            sparkle.transform.localScale = Vector3.one;
            ParticleSystem.MainModule main = sparkle.GetComponent<ParticleSystem>().main;
            main.startColor = SparkleColor;
            ModLog.Info("DynamiteSetup: light red sparkle added to " + stick.name + " (copied from the Wood item)");
        }
        else
        {
            ModLog.Warn("DynamiteSetup: no Wood item sparkle found - the placed " + stick.name + " shows none");
        }

        ModLog.Verbose($"DynamiteSetup.AddSparkle: {stick.name}, returns {there}");
        return there;
    }

    /// <summary>
    ///     Scripts first (they need the rest), then physics, then everything but the transform and the particles.
    /// </summary>
    private static void KeepOnlyParticles(GameObject sparkle)
    {
        foreach (Transform child in sparkle.transform.Cast<Transform>().ToList())
        {
            Object.DestroyImmediate(child.gameObject);
        }

        PrefabParts.RemoveAll<MonoBehaviour>(sparkle);
        PrefabParts.RemoveAll<Collider>(sparkle);
        PrefabParts.RemoveAll<Rigidbody>(sparkle);
        List<Component> others = sparkle.GetComponents<Component>()
            .Where(c => c is not Transform && c is not ParticleSystem && c is not ParticleSystemRenderer).ToList();
        others.ForEach(Object.DestroyImmediate);
        ModLog.Verbose($"DynamiteSetup.KeepOnlyParticles: {others.Count} other part(s) removed");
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

    private static bool AttachHandModel(GameObject item, bool stickGrip)
    {
        Transform attach = item.transform.Find("attach");
        Transform model = item.transform.Find("gp_model");
        bool possible = attach != null && model != null;
        if (!possible)
        {
            ModLog.Warn("DynamiteSetup: no hand model - attach " + (attach != null) + ", bundle model " +
                        (model != null));
        }
        else if (attach.Find("gp_model") == null)
        {
            PutInHand(attach, model, stickGrip);
        }
        else
        {
            // the hand model is there already
        }

        ModLog.Verbose($"DynamiteSetup.AttachHandModel: {item.name}, returns {possible}");
        return possible;
    }

    /// <summary>The grip values are fitted on the vanilla Player + Club attach in the AssetRipper project
    /// (T-009j).</summary>
    private static void PutInHand(Transform attach, Transform model, bool stickGrip)
    {
        foreach (Renderer old in attach.GetComponentsInChildren<Renderer>(true))
        {
            old.enabled = false;
        }

        GameObject copy = Object.Instantiate(model.gameObject, attach);
        copy.name = "gp_model";
        copy.transform.localPosition = stickGrip ? HandGripPosition : PackGripPosition;
        copy.transform.localRotation = Quaternion.Euler(stickGrip ? HandGripEuler : PackGripEuler);
        copy.transform.localScale = Vector3.one;
        PrefabParts.RemoveAll<Collider>(copy);
        PrefabParts.SetLayer(copy, attach.gameObject.layer);
        bool shown = ShowAll(copy, out Bounds b);
        ModLog.Info($"DynamiteSetup: hand model on the attach point, local position " +
                    $"{copy.transform.localPosition:0.000}, stick grip {stickGrip} (expected: centre near (0, 0, " +
                    $"0.02), long axis along +Z), shown {shown}, bounds centre in attach space " +
                    $"{attach.InverseTransformPoint(b.center):0.000}, size {b.size:0.000}");
    }
}
