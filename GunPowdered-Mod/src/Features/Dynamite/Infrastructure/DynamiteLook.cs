// DynamiteLook.cs - how a stick of dynamite looks: model, fuse sparkle, in the hand

using GunPowdered.Integrations.Valheim;
using System.Collections.Generic;
using System.Linq;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Dynamite.Infrastructure;

/// <summary>
///     Builds the visible parts of a charge. Expected outcome: the model without its own colliders, a sparkle at the
///     fuse, the item held the right way round.
/// </summary>
internal static class DynamiteLook
{
    /// <summary>Puts a copy of the item's model on the stick; returns its size in the stick's space.</summary>
    internal static Bounds AddLook(GameObject stick, Transform model)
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

        ModLog.Verbose($"DynamiteLook.AddLook: {stick.name}, model there {model != null}, size {b.size:0.00}");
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

        ModLog.Verbose($"DynamiteLook.ShowAll: {look.name}, {renderers.Length} renderer(s)");
        return renderers.Length > 0;
    }

    /// <summary>
    ///     D-158 (user 2026-11-23: "add the sparkling effect, that dropped items have, to the placed dynamite ... so
    ///     the player can better identify where the dynamite has been placed"): the game's dropped-item sparkle is a
    ///     particle system on every item prefab's root (Wood.prefab, Coins.prefab ...). A copy of the Wood one, without
    ///     anything else of the item, goes on the placed stick, light red. Expected outcome: true when the sparkle was
    ///     added.
    /// </summary>
    internal static bool AddSparkle(GameObject stick, Bounds bounds)
    {
        GameObject wood = KyPrefabs.Asset<GameObject>("Wood");
        bool there = wood != null && wood.GetComponent<ParticleSystem>() != null;
        if (there)
        {
            // the charge prefab lies under the inactive prefab root (KyPrefabs), so the copy's game scripts (ItemDrop,
            // ZNetView ...) never wake up before they go
            GameObject sparkle = Object.Instantiate(wood, stick.transform);
            sparkle.name = DynamiteSetup.SparkleName;
            KeepOnlyParticles(sparkle);
            sparkle.transform.localPosition = bounds.center;
            sparkle.transform.localRotation = Quaternion.identity;
            sparkle.transform.localScale = Vector3.one;
            ParticleSystem.MainModule main = sparkle.GetComponent<ParticleSystem>().main;
            main.startColor = DynamiteSetup.SparkleColor;
            ModLog.Info("DynamiteSetup: light red sparkle added to " + stick.name + " (copied from the Wood item)");
        }
        else
        {
            ModLog.Warn("DynamiteSetup: no Wood item sparkle found - the placed " + stick.name + " shows none");
        }

        ModLog.Verbose($"DynamiteLook.AddSparkle: {stick.name}, returns {there}");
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
        ModLog.Verbose($"DynamiteLook.KeepOnlyParticles: {others.Count} other part(s) removed");
    }

    internal static bool AttachHandModel(GameObject item, bool stickGrip)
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

        ModLog.Verbose($"DynamiteLook.AttachHandModel: {item.name}, returns {possible}");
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
        copy.transform.localPosition = stickGrip ? DynamiteSetup.HandGripPosition : DynamiteSetup.PackGripPosition;
        copy.transform.localRotation = Quaternion.Euler(stickGrip ? DynamiteSetup.HandGripEuler
            : DynamiteSetup.PackGripEuler);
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
