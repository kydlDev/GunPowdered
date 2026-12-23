// GrenadePrefabParts.cs - The model in the hand and the blast without digging, for the Spiked Grenade's prefabs

using GunPowdered.Integrations.Valheim;
using System;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Infrastructure;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Features.Grenades.Infrastructure;

/// <summary>
///     Changes the parts of the Spiked Grenade's cloned prefabs: the model shown in the hand, and no digging by the
///     blast.
/// </summary>
internal static class GrenadePrefabParts
{
    /// <summary>
    ///     The game shows only the item's "attach" child in the hand (VisEquipment); BundleVisuals put the bundle model
    ///     at the item's root and hid the Ooze Bomb's own ball, so the hand would be empty. A copy of the model goes
    ///     under "attach", centred where the ball was. Expected outcome: true when "attach" holds the copy (false when
    ///     the item has no "attach" or no bundle model; then the hand shows nothing new).
    /// </summary>
    internal static bool AttachHandModel(GameObject item)
    {
        Transform attach = item.transform.Find("attach");
        Transform model = item.transform.Find("gp_model");
        if (attach == null || model == null)
        {
            ModLog.Warn(
                "GrenadeSetup: no hand model - attach " + (attach != null) + ", bundle model " + (model != null));
            return false;
        }

        if (attach.Find("gp_model") != null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"GrenadePrefabParts.AttachHandModel: returns true because attach.Find(\"gp_model\") != null " +
                        $"(line 222) - item={RuleLog.Shown(item)}");
            }

            return true;
        }

        Renderer old = attach.GetComponentInChildren<Renderer>(true);
        Vector3 centre = old != null ? attach.InverseTransformPoint(old.transform.position) : Vector3.zero;
        GameObject copy = Object.Instantiate(model.gameObject, attach);
        copy.name = "gp_model";
        copy.transform.localRotation = Quaternion.identity;
        copy.transform.localScale = Vector3.one;
        copy.transform.localPosition = centre - Vector3.up * GrenadeLanded.PotCentreHeight;
        foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = attach.gameObject.layer;
        }

        foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = true;
        }

        ModLog.Verbose("GrenadeSetup: hand model under attach at " + copy.transform.localPosition.ToString("0.000") +
                       " (the vanilla ball was " + (old != null ? old.name : "not found") + ")");
        return attach.Find("gp_model") != null;
    }

    // The dynamite's blast digs the ground (a TerrainOp it spawns or carries); the grenade must not.
    internal static void StripTerrainWork(GameObject explosion)
    {
        int removed = 0;
        foreach (TerrainOp op in explosion.GetComponentsInChildren<TerrainOp>(true))
        {
            Object.DestroyImmediate(op);
            removed++;
        }

        ModLog.Verbose("GrenadeSetup: " + removed + " terrain op(s) removed from " + explosion.name);
    }
}
