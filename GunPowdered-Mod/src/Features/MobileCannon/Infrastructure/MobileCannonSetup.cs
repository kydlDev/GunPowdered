// MobileCannonSetup.cs - The Mobile Cannon piece is a clone of the game's Cart (D-104): the cart's physics stay ...

using System.Collections.Generic;
using GunPowdered.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     The Mobile Cannon piece is a clone of the game's Cart (D-104): the cart's physics stay (body, two wheel
///     rigidbodies on joints, Vagon pull joint, network sync), its looks, its load and its storage go, and the bundle's
///     cannon model rides on it. The model is turned so the TRAIL points to the cart's pull side (+Z): the player grabs
///     the trail end and the muzzle points back while it is pulled, like a field gun. The visible wheels follow the
///     cart's physics wheels (MobileCannonWheels).
/// </summary>
internal static class MobileCannonSetup
{
    internal const string ModelName = "gp_model",
        PushName = "PushPoint",
        TrailName = "HarnessPoint",
        GripA = "HandleGripA",
        GripB = "HandleGripB";

    /// <summary>D-182 (user 2026-11-24): the Mobile Cannon has 2500 health (the cart it is cloned from has far
    /// less).</summary>
    internal const float Health = 2500f;

    /// <summary>
    ///     The model sits 13 cm back so its axle lies on the cart's wheel axle (cart wheels at z -0.13, the cannon's at
    ///     z 0), turned 180 degrees.
    /// </summary>
    internal static readonly Vector3 ModelOffset = new(0f, 0f, -0.13f);

    private static readonly AccessTools.FieldRef<Vagon, Container> ContainerRef =
        AccessTools.FieldRefAccess<Vagon, Container>("m_container");

    /// <summary>
    ///     Called by the ItemRegistry after the bundle look is in place. Expected outcome: true when the cart physics,
    ///     the model and the pull point are set.
    /// </summary>
    internal static bool Configure(GameObject piece)
    {
        Vagon vagon = piece != null ? piece.GetComponent<Vagon>() : null;
        Transform model = piece != null ? piece.transform.Find(ModelName) : null;
        if (vagon == null || model == null)
        {
            ModLog.Warn("MobileCannonSetup: not a cart clone with a bundle model - vagon " + (vagon != null) +
                        ", model " + (model != null));
            return false;
        }

        int colliders = RestoreCartColliders(piece, model);
        int hidden = HideCartLooks(piece, model);
        RemoveCartLoad(piece, vagon);

        model.localRotation = Quaternion.Euler(0f, 180f, 0f);
        model.localPosition = ModelOffset;
        Transform
            trail = model.Find(PushName) ?? model.Find(TrailName); // D-107: the player stands behind the push handle
        bool pull = trail != null && vagon.m_attachPoint != null;
        if (pull)
        {
            Vector3 local = piece.transform.InverseTransformPoint(trail.position);
            vagon.m_attachPoint.localPosition = local;
            if (vagon.m_lineAttachPoints0 != null)
            {
                vagon.m_lineAttachPoints0.localPosition = local + new Vector3(0.12f, 0f, 0f);
            }

            if (vagon.m_lineAttachPoints1 != null)
            {
                vagon.m_lineAttachPoints1.localPosition = local - new Vector3(0.12f, 0f, 0f);
            }
        }

        AddTrailFoot(piece);
        MakeFireProof(piece);
        vagon.m_name = Loc.Token("gunpowdered_name_mobile_cannon");
        if (piece.GetComponent<MobileCannonWheels>() == null)
        {
            piece.AddComponent<MobileCannonWheels>();
        }

        if (piece.GetComponent<MobileCannonPull>() == null)
        {
            piece.AddComponent<MobileCannonPull>();
        }

        if (piece.GetComponent<MobileCannonAim>() == null)
        {
            piece.AddComponent<MobileCannonAim>();
        }

        if (piece.GetComponent<MobileCannonGun>() == null)
        {
            piece.AddComponent<MobileCannonGun>();
        }

        if (piece.GetComponent<MobileCannonTow>() == null)
        {
            piece.AddComponent<MobileCannonTow>();
        }

        ModLog.Verbose("MobileCannonSetup: cart colliders on " + colliders + ", cart looks hidden " + hidden +
                       ", pull point "
                       + (pull ? vagon.m_attachPoint.localPosition.ToString("0.00") : "missing") + ", wheels " +
                       (vagon.m_wheels != null ? vagon.m_wheels.Length : 0));
        bool configure = pull && colliders > 0;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonSetup.Configure: returns {configure} (line 58)");
        }

        return configure;
    }

    /// <summary>
    ///     User 2026-11-24: the Mobile Cannon (an Ashlands weapon) is immune to fire and lava. WearNTear: fire damage
    ///     Immune, it never catches fire (m_burnable off), and m_ashDamageImmune skips both the lava ground damage and
    ///     the Ashlands ash damage (WearNTear.UpdateAshlandsDamage).
    /// </summary>
    private static void MakeFireProof(GameObject piece)
    {
        WearNTear wnt = piece.GetComponent<WearNTear>();
        if (wnt == null)
        {
            ModLog.Warn("MobileCannonSetup.MakeFireProof: no WearNTear on " + piece.name +
                        " - fire and lava would damage it");
            return;
        }

        wnt.m_damages.m_fire = HitData.DamageModifier.Immune;
        wnt.m_burnable = false;
        wnt.m_ashDamageImmune = true;
        wnt.m_health = Health;
        ModLog.Info("MobileCannonSetup: " + piece.name + " fire " + wnt.m_damages.m_fire + ", burnable " +
                    wnt.m_burnable + ", lava / ash immune " + wnt.m_ashDamageImmune + ", health " + wnt.m_health);
    }

    /// <summary>
    ///     BundleVisuals switched every solid collider off; the cart needs its body boxes and its wheel colliders back.
    ///     The model's own colliders stay off.
    /// </summary>
    private static int RestoreCartColliders(GameObject piece, Transform model)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"MobileCannonSetup.RestoreCartColliders(piece={RuleLog.Shown(piece)}, model={RuleLog.Shown(model)})");
        }

        int n = 0;
        foreach (Collider c in piece.GetComponentsInChildren<Collider>(true))
        {
            if (c.transform.IsChildOf(model) || c.isTrigger)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "MobileCannonSetup.RestoreCartColliders: skips to the next item (continue) because " +
                            "c.transform.IsChildOf(model) || c.isTrigger (line 68)");
                }

                continue;
            }

            if (c.transform == piece.transform && c is BoxCollider)
            {
                Object.DestroyImmediate(c); // the bundle prefab's own box: the cart's body boxes do that job
                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Verbose(
                            $"MobileCannonSetup.RestoreCartColliders: skips to the next item (continue) (line 72) - " +
                                $"piece={RuleLog.Shown(piece)}, model={RuleLog.Shown(model)}");
                    }

                    continue;
                }
            }

            c.enabled = true;
            n++;
        }

        int restoreCartColliders = n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonSetup.RestoreCartColliders: returns {restoreCartColliders} (line 77)");
        }

        return restoreCartColliders;
    }

    /// <summary>
    ///     Switches off every renderer of the cart itself (body, wheels, worn / broken states); the cannon model is the
    ///     only look.
    /// </summary>
    private static int HideCartLooks(GameObject piece, Transform model)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"MobileCannonSetup.HideCartLooks(piece={RuleLog.Shown(piece)}, model={RuleLog.Shown(model)})");
        }

        int n = 0;
        foreach (Renderer r in piece.GetComponentsInChildren<Renderer>(true))
        {
            if (r.transform.IsChildOf(model) || r is LineRenderer)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "MobileCannonSetup.HideCartLooks: skips to the next item (continue) because " +
                            "r.transform.IsChildOf(model) || r is LineRenderer (line 87)");
                }

                continue;
            }

            r.enabled = false;
            n++;
        }

        int hideCartLooks = n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonSetup.HideCartLooks: returns {hideCartLooks} (line 91)");
        }

        return hideCartLooks;
    }

    /// <summary>The cart's boxes-and-barrels load and its storage chest are not part of a cannon.</summary>
    private static void RemoveCartLoad(GameObject piece, Vagon vagon)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"MobileCannonSetup.RemoveCartLoad(piece={RuleLog.Shown(piece)}, vagon={RuleLog.Shown(vagon)})");
        }

        Transform load = piece.transform.Find("load");
        if (load != null)
        {
            Object.DestroyImmediate(load.gameObject);
        }

        vagon.m_loadVis = new List<Vagon.LoadData>();
        Container chest = ContainerRef(vagon);
        if (chest != null)
        {
            Object.DestroyImmediate(chest.gameObject);
        }

        ContainerRef(vagon) = null;
    }

    /// <summary>
    ///     The cart rests on its shafts and tips about 12 degrees (lab a8crank2: barrel 27.5 deg at crank 15). A field
    ///     gun rests on its trail: a box under the trail end reaches the ground at the same height as the wheels, so a
    ///     parked cannon stands level; the cart's own shaft colliders go.
    /// </summary>
    private static void AddTrailFoot(GameObject piece)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonSetup.AddTrailFoot(piece={RuleLog.Shown(piece)})");
        }

        foreach (Collider c in piece.GetComponentsInChildren<Collider>(true))
        {
            if (c.name.StartsWith("handle"))
            {
                c.enabled = false;
            }
        }

        if (piece.transform.Find("gp_trail_foot") != null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "MobileCannonSetup.AddTrailFoot: returns because piece.transform.Find(\"gp_trail_foot\") != null " +
                        "(line 114)");
            }

            return;
        }

        var foot = new GameObject("gp_trail_foot");
        foot.layer = piece.layer;
        foot.transform.SetParent(piece.transform, false);
        foot.transform.localPosition = new Vector3(0f, 0.17f, 1.52f);
        BoxCollider box = foot.AddComponent<BoxCollider>();
        box.size = new Vector3(0.5f, 0.34f, 0.3f);
    }
}
