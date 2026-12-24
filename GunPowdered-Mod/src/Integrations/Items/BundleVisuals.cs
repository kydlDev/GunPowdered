// BundleVisuals.cs - Gives a prefab cloned from a vanilla placeholder (D-013) the look of this mod's ...

using GunPowdered.Bootstrap;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.Items;

/// <summary>
///     Gives a prefab cloned from a vanilla placeholder (D-013) the look of this mod's AssetBundle (D-027): the clone
///     keeps all its game behaviour (item data, piece, pickable, network view), its own meshes and solid colliders are
///     switched off, and the bundle's model (the child "model" of the bundle prefab with the same name as the prefab
///     id) is added in their place together with its colliders, on the clone's physics layer. Without a bundle, or
///     without the prefab in it, the clone keeps the placeholder's look and one warning is logged.
/// </summary>
internal static class BundleVisuals
{
    private const double MissingLogSeconds = 600d;

    private const string ModelChild = "gp_model";
    private const string CollidersChild = "colliders";

    /// <summary>
    ///     Swaps the look of a cloned prefab for the bundle model. Expected outcome: true when the bundle model was
    ///     added; false (look unchanged) when there is no bundle or no such prefab.
    /// </summary>
    internal static bool Apply(string id, GameObject target)
    {
        GameObject source = Plugin.Bundle != null ? Plugin.Bundle.LoadAsset<GameObject>(id) : null;
        Transform model = source != null ? source.transform.Find("model") : null;
        if (target == null || model == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("visual-missing-" + id, MissingLogSeconds,
                    "BundleVisuals: no bundle model for " + id + ", the placeholder look stays");
            }

            return false;
        }

        if (target.transform.Find(ModelChild) != null)
        {
            if (RuleLog.Take("BundleVisuals.Apply:29", RuleLog.StatusSeconds))
            {
                ModLog.Every("BundleVisuals.Apply:29", RuleLog.StatusSeconds,
                    $"BundleVisuals.Apply: returns true because target.transform.Find(ModelChild) != null (line 29) " +
                    $"- id={RuleLog.Shown(id)}, target={RuleLog.Shown(target)}");
            }

            return true;
        } // already swapped

        HideOwnLook(target);
        CopyPart(model, target, ModelChild).localScale = Vector3.one;

        // a bundle prefab may carry its solid shapes as a child "colliders" (the Cannon Stock: a base and two trestles
        // instead of one box)
        Transform shapes = source.transform.Find(CollidersChild);
        if (shapes != null)
        {
            CopyPart(shapes, target, "gp_colliders");
        }

        CopyShape(source, target);
        ModLog.Verbose("BundleVisuals: " + id + " now uses the bundle model, layer " +
                       LayerMask.LayerToName(target.layer));
        return true;
    }

    private static void HideOwnLook(GameObject target)
    {
        Renderer[] looks = target.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in looks)
        {
            r.enabled = false;
        }

        foreach (Collider c in target.GetComponentsInChildren<Collider>(true))
        {
            c.enabled = c.enabled && c.isTrigger;
        }

        ModLog.Verbose($"BundleVisuals.HideOwnLook: {looks.Length} renderers of {target.name} off");
    }

    // a model that is not at the root's origin (the Hand Cannon lies on its barrel) keeps its offset; the copy gets the
    // target's layer
    private static Transform CopyPart(Transform part, GameObject target, string newName)
    {
        GameObject copy = Object.Instantiate(part.gameObject, target.transform);
        copy.name = newName;
        copy.transform.localPosition = part.localPosition;
        copy.transform.localRotation = part.localRotation;
        SetLayer(copy, target.layer);
        ModLog.Verbose($"BundleVisuals.CopyPart: {newName} on {target.name}");
        return copy.transform;
    }

    // a round item (the Cannon Ball) carries a sphere instead of a box; without it the dropped item would fall through
    // the ground
    private static void CopyShape(GameObject source, GameObject target)
    {
        BoxCollider box = source.GetComponent<BoxCollider>();
        if (box != null)
        {
            BoxCollider mine = target.AddComponent<BoxCollider>();
            mine.center = box.center;
            mine.size = box.size;
        }

        SphereCollider sphere = source.GetComponent<SphereCollider>();
        if (sphere != null)
        {
            SphereCollider mine = target.AddComponent<SphereCollider>();
            mine.center = sphere.center;
            mine.radius = sphere.radius;
        }

        ModLog.Verbose($"BundleVisuals.CopyShape: {target.name}, box {box != null}, sphere {sphere != null}");
    }

    /// <summary>
    ///     Copies another named child of a bundle prefab onto the target (the Cannon Stock's "mounted_barrel": the
    ///     cannon as it lies on the stock), on the target's layer, keeping its local position, rotation and active
    ///     state. Expected outcome: the copy (named newName), or null when the bundle or the child is missing (one
    ///     warning is logged).
    /// </summary>
    internal static GameObject CopyChild(string id, GameObject target, string child, string newName)
    {
        GameObject source = Plugin.Bundle != null ? Plugin.Bundle.LoadAsset<GameObject>(id) : null;
        Transform part = source != null ? source.transform.Find(child) : null;
        if (target == null || part == null)
        {
            ModLog.Warn("BundleVisuals: no child '" + child + "' in the bundle prefab " + id);
            return null;
        }

        Transform existing = target.transform.Find(newName);
        if (existing != null)
        {
            GameObject copyChild = existing.gameObject;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BundleVisuals.CopyChild: returns {copyChild} because existing != null (line 86)");
            }

            return copyChild;
        }

        GameObject copy = Object.Instantiate(part.gameObject, target.transform);
        copy.name = newName;
        copy.transform.localPosition = part.localPosition;
        copy.transform.localRotation = part.localRotation;
        copy.transform.localScale = part.localScale;
        copy.SetActive(part.gameObject.activeSelf);
        SetLayer(copy, target.layer);
        ModLog.Verbose("BundleVisuals: " + id + " got the bundle child " + child + " as " + newName + " at " +
                       copy.transform.localPosition.ToString("0.000"));
        return copy;
    }

    /// <summary>
    ///     The bundle's inventory / build menu icon of a prefab id. Expected outcome: the sprite, or null when there is
    ///     no bundle or no such icon.
    /// </summary>
    internal static Sprite Icon(string id)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BundleVisuals.Icon(id={RuleLog.Shown(id)})");
        }

        return Plugin.Bundle != null ? Plugin.Bundle.LoadAsset<Sprite>(IconName(id)) : null;
    }

    /// <summary>
    ///     The icon file name (without extension) of a prefab id: the id without GP_, except the Leaching Station.
    /// </summary>
    internal static string IconName(string id)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BundleVisuals.IconName(id={RuleLog.Shown(id)})");
        }

        if (id == GunPowderedPrefabs.LeachingVat)
        {
            if (RuleLog.Take("BundleVisuals.IconName:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("BundleVisuals.IconName:1", RuleLog.StatusSeconds,
                    $"BundleVisuals.IconName: returns 'LeachingStation' because id == GunPowderedPrefabs.LeachingVat " +
                    $"- id={RuleLog.Shown(id)}");
            }

            return "LeachingStation";
        }

        string iconName = id.StartsWith("GP_") ? id.Substring(3) : id;
        if (RuleLog.Take("BundleVisuals.IconName:110", RuleLog.StatusSeconds))
        {
            ModLog.Every("BundleVisuals.IconName:110", RuleLog.StatusSeconds,
                $"BundleVisuals.IconName: returns {iconName} (line 110)");
        }

        return iconName;
    }

    private static void SetLayer(GameObject go, int layer)
    {
        if (RuleLog.Take("BundleVisuals.SetLayer", RuleLog.StatusSeconds))
        {
            ModLog.Every("BundleVisuals.SetLayer", RuleLog.StatusSeconds,
                $"BundleVisuals.SetLayer(go={RuleLog.Shown(go)}, layer={RuleLog.Shown(layer)})");
        }

        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = layer;
        }
    }
}
