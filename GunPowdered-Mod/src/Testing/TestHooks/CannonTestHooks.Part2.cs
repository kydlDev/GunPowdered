// CannonTestHooks.Part2.cs - more members of CannonTestHooks (class split: no class over 500 lines)

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Cannon.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

internal static partial class CannonTestHooks
{
    private const float SmallestLift = 0.01f;
    private const float HurtHealth = 0.5f;
    private const float RayStartHeight = 50f;
    private const float RayLength = 120f;

    /// Lifts a placed piece whose colliders reach below the ground (a pivot in the middle, like the wood wall) so it
    /// stands on the ground. Returns the collider bounds for the log.
    private static string StandOnGround(GameObject made, float groundY)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.StandOnGround(made={made}, groundY={groundY})");
        }

        Collider[] cols = made.GetComponentsInChildren<Collider>();
        if (cols.Length == 0)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CannonTestHooks.StandOnGround: returns \"no collider\" because cols.Length == 0 (line 255)");
            }

            return "no collider";
        }

        Bounds b = cols[0].bounds;
        foreach (Collider col in cols)
        {
            b.Encapsulate(col.bounds);
        }

        float lift = groundY - b.min.y;
        if (lift > SmallestLift)
        {
            made.transform.position += Vector3.up * lift;
        }

        string standOnGround = "colliders y " + F(b.min.y) + ".." + F(b.max.y) + ", lifted " +
                               F(lift > 0.01f ? lift : 0f) + " m";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.StandOnGround: returns {standOnGround} (line 260)");
        }

        return standOnGround;
    }

    /// How many of the placed creatures of a prefab have lost health.
    [TestHook("GunPowdered.cannonHurt")]
    private static int Hurt(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.Hurt(prefab={prefab})");
        }

        int n = 0;
        foreach (GameObject g in Placed)
        {
            Character c = g != null ? g.GetComponent<Character>() : null;
            if (c != null && Utils.GetPrefabName(g) == prefab &&
                (c.IsDead() || c.GetHealth() < c.GetMaxHealth() - HurtHealth))
            {
                n++;
            }
        }

        int hurt = n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.Hurt: returns {hurt} (line 274)");
        }

        return hurt;
    }

    /// What the right hand shows: "N renderers, enabled M, size X m, at Y m from the hand, lossy scale S" of the
    /// objects under the hand joint.
    [TestHook("GunPowdered.rightHandInfo")]
    private static string RightHandInfo()
    {
        Player p = Player.m_localPlayer;
        VisEquipment vis = p != null ? p.GetComponent<VisEquipment>() : null;
        if (vis == null || vis.m_rightHand == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CannonTestHooks.RightHandInfo: returns \"no hand\" because vis == null || vis.m_rightHand == " +
                        "null (line 283)");
            }

            return "no hand";
        }

        int n = 0, on = 0;
        var b = new Bounds(vis.m_rightHand.position, Vector3.zero);
        foreach (Renderer r in vis.m_rightHand.GetComponentsInChildren<Renderer>(true))
        {
            n++;
            if (!r.enabled || !r.gameObject.activeInHierarchy)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "CannonTestHooks.RightHandInfo: skips to the next item (continue) because !r.enabled || " +
                            "!r.gameObject.activeInHierarchy (line 289)");
                }

                continue;
            }

            on++;
            b.Encapsulate(r.bounds);
        }

        var names = new List<string>();
        foreach (Transform c in vis.m_rightHand)
        {
            names.Add(c.name);
        }

        string info = n + " renderers, enabled " + on + ", size " + F(b.size.magnitude) + " m, centre " +
                      F(Vector3.Distance(b.center, vis.m_rightHand.position))
                      + " m from the hand, hand lossy scale " + vis.m_rightHand.lossyScale.ToString("0.00") +
                      ", children: " + string.Join(", ", names.ToArray());
        ModLog.Info("CannonTestHooks: right hand " + info);
        return info;
    }

    /// Sets the third-person camera's distance from the player in metres (close-up pictures; the game's default is 4).
    /// Returns the old distance.
    [TestHook("GunPowdered.cameraDistance")]
    private static float CameraDistance(double metres)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.CameraDistance(metres={metres})");
        }

        if (GameCamera.instance == null)
        {
            return -1f;
        }

        FieldInfo field = AccessTools.Field(typeof(GameCamera), "m_distance");
        float old = (float)field.GetValue(GameCamera.instance);
        field.SetValue(GameCamera.instance, (float)metres);
        float cameraDistanceResult = old;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.CameraDistance: returns {cameraDistanceResult} (line 310)");
        }

        return cameraDistanceResult;
    }

    /// How many of the objects placed on the line with that prefab still exist (a rock the ball broke is gone).
    [TestHook("GunPowdered.cannonPlacedLeft")]
    private static int PlacedLeft(string prefab)
    {
        int n = 0;
        foreach (GameObject g in Placed)
        {
            if (g != null && Utils.GetPrefabName(g) == prefab)
            {
                n++;
            }
        }

        ModLog.Verbose("CannonTestHooks: " + n + " placed " + prefab + " left");
        return n;
    }

    /// Tames the creatures of that prefab placed on the line (the game's own Character.SetTamed). Returns how many are
    /// tamed now.
    [TestHook("GunPowdered.cannonTame")]
    private static int Tame(string prefab)
    {
        int n = 0;
        foreach (GameObject g in Placed)
        {
            Character c = g != null && Utils.GetPrefabName(g) == prefab ? g.GetComponent<Character>() : null;
            if (c == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "CannonTestHooks.Tame: skips to the next item (continue) because c == null (line 332)");
                }

                continue;
            }

            c.SetTamed(true);
            if (c.IsTamed())
            {
                n++;
            }
        }

        ModLog.Verbose("CannonTestHooks: tamed " + n + " " + prefab);
        return n;
    }

    /// Turns the local player's PvP (the game's friendly-fire switch) on or off. Returns the state the game reports
    /// afterwards.
    [TestHook("GunPowdered.setPvp")]
    private static bool SetPvp(bool on)
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CannonTestHooks.SetPvp: throws new System.InvalidOperationException(\"no local player\") " +
                        "because p == null (line 345)");
            }

            throw new InvalidOperationException("no local player");
        }

        p.SetPVP(on);
        ModLog.Verbose("CannonTestHooks: PvP asked " + on + ", now " + p.IsPVPEnabled());
        return p.IsPVPEnabled();
    }

    /// Removes the stock, what was placed on the line, rock fragments the ball left, the aim override and PvP (the end
    /// of every cannon test, before cleanArena; killall / removedrops do not touch rocks).
    [TestHook("GunPowdered.cannonCleanup")]
    private static string Cleanup()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CannonTestHooks.Cleanup()");
        }

        CannonAim.End("test cleanup");
        CannonAim.TestAim = null;
        Player me = Player.m_localPlayer;
        if (me != null && me.IsPVPEnabled())
        {
            me.SetPVP(false);
        }

        RemoveStock();
        int removed = 0;
        foreach (GameObject g in Placed)
        {
            ZNetView nv = g != null ? g.GetComponent<ZNetView>() : null;
            if (nv != null && nv.IsValid())
            {
                nv.ClaimOwnership();
                ZNetScene.instance.Destroy(g);
                removed++;
            }
        }

        Placed.Clear();
        int fragments = RemoveRockFragments(me != null ? me.transform.position : Vector3.zero, 60f);
        string cleanupResult = "cleaned " + removed + ", rock fragments " + fragments;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.Cleanup: returns {cleanupResult} (line 370)");
        }

        return cleanupResult;
    }

    // a rock the ball breaks leaves fragments (a "..._frac" prefab or a "___MineRock5" object, run a5cannon1); the
    // arena has no rocks of its own, so every MineRock5 / fragment near the player is debris and the next test must not
    // find it on the line
    private static int RemoveRockFragments(Vector3 around, float radius)
    {
        int n = 0;
        foreach (ZNetView nv in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
        {
            if (nv == null || !nv.IsValid() || Vector3.Distance(nv.transform.position, around) > radius)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "CannonTestHooks.RemoveRockFragments: skips to the next item (continue) because nv == null " +
                            "|| !nv.IsValid() || Vector3.Distance(nv.transform.position, around) > radius (line 380)");
                }

                continue;
            }

            bool debris = nv.GetComponent<MineRock5>() != null || Utils.GetPrefabName(nv.gameObject).EndsWith("_frac");
            if (!debris)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "CannonTestHooks.RemoveRockFragments: skips to the next item (continue) because !debris " +
                            "(line 382)");
                }

                continue;
            }

            nv.ClaimOwnership();
            ZNetScene.instance.Destroy(nv.gameObject);
            n++;
        }

        ModLog.Verbose("CannonTestHooks: removed " + n + " rock fragment(s) within " + F(radius) + " m");
        return n;
    }

    private static void RemoveStock()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CannonTestHooks.RemoveStock()");
        }

        if (_stock == null)
        {
            return;
        }

        ZNetView nv = _stock.GetComponent<ZNetView>();
        if (nv != null && nv.IsValid())
        {
            nv.ClaimOwnership();
            ZNetScene.instance.Destroy(_stock.gameObject);
        }

        _stock = null;
    }

    private static int Drops(string prefab, Vector3 at, float radius)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.Drops(prefab={prefab}, at={at}, radius={radius})");
        }

        int n = 0;
        foreach (ItemDrop d in Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None))
        {
            if (Utils.GetPrefabName(d.gameObject) == prefab && Vector3.Distance(d.transform.position, at) <= radius)
            {
                n += d.m_itemData.m_stack;
            }
        }

        int dropsResult = n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.Drops: returns {dropsResult} (line 406)");
        }

        return dropsResult;
    }

    private static float Ground(Vector3 at)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.Ground(at={at})");
        }

        RaycastHit h;
        if (Physics.Raycast(at + Vector3.up * RayStartHeight, Vector3.down, out h, RayLength,
                LayerMask.GetMask("Default", "static_solid", "terrain"), QueryTriggerInteraction.Ignore))
        {
            float groundResult = h.point.y;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"CannonTestHooks.Ground: returns {groundResult} because Physics.Raycast(at + (Vector3.up * " +
                        $"50f), Vector3.down, out h, 120f, LayerMask.GetMask(\"Default\", \"static_solid\", " +
                        $"\"terrain\"), QueryTriggerInteraction.Ignore) (line 413)");
            }

            return groundResult;
        }

        float groundValue = at.y;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.Ground: returns {groundValue} (line 414)");
        }

        return groundValue;
    }

    private static string F(float f)
    {
        return f.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
