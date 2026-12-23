// ExplosiveArrowTestHooks.cs - TestLab hooks for the Explosive Arrow (D-100). The shot uses the arrow's own flight ...

using System.Collections.Generic;
using GunPowdered.Core;
using GunPowdered.Features.ExplosiveArrows.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     TestLab hooks for the Explosive Arrow (D-100). The shot uses the arrow's own flight prefab and Projectile.Setup
///     like a bow does (owner = the local player, the arrow as the ammunition), aimed straight at a target, so the
///     flight, the burst and the damage are the real ones; only the bow's draw and aim are left out.
/// </summary>
internal static class ExplosiveArrowTestHooks
{
    private const float ShotSeconds = 6f;

    private const float ShotSpeed = 60f;
    private static float _shotAt = -99f;

    private static readonly List<GameObject> Placed = new();

    /// <summary>
    ///     What the arrow is: "ammo &lt;type&gt;, item &lt;type&gt;, pierce P, flight F, burst B, radius R, props H,
    ///     after life A".
    /// </summary>
    [TestHook("GunPowdered.explosiveArrowInfo")]
    private static string Info()
    {
        if (RuleLog.Due("ExplosiveArrowTestHooks.Info", RuleLog.StatusSeconds))
        {
            ModLog.Every("ExplosiveArrowTestHooks.Info", RuleLog.StatusSeconds, "ExplosiveArrowTestHooks.Info()");
        }

        GameObject item = ExplosiveArrowSetup.Item;
        if (item == null)
        {
            if (RuleLog.Due("ExplosiveArrowTestHooks.Info:24", RuleLog.StatusSeconds))
            {
                ModLog.Every("ExplosiveArrowTestHooks.Info:24", RuleLog.StatusSeconds,
                    "ExplosiveArrowTestHooks.Info: returns \"no arrow\" because item == null (line 24)");
            }

            return "no arrow";
        }

        ItemDrop.ItemData.SharedData s = item.GetComponent<ItemDrop>().m_itemData.m_shared;
        Aoe blast = ExplosiveArrowSetup.Explosion != null ? ExplosiveArrowSetup.Explosion.GetComponent<Aoe>() : null;
        Projectile flight = ExplosiveArrowSetup.Projectile != null
            ? ExplosiveArrowSetup.Projectile.GetComponent<Projectile>()
            : null;
        string projectile = s.m_attack.m_attackProjectile != null ? s.m_attack.m_attackProjectile.name : "none";
        string burst = flight != null && flight.m_spawnOnHit != null ? flight.m_spawnOnHit.name : "none";
        string radius = blast != null ? blast.m_radius.ToString("0.#") : "-";
        bool props = blast != null && blast.m_hitProps;
        bool late = blast != null && blast.m_hitAfterTtl;
        bool again = flight != null && flight.m_respawnItemOnHit;
        return $"ammo {s.m_ammoType}, item {s.m_itemType}, pierce {s.m_damages.m_pierce}, flight {projectile}, burst " +
               $"{burst}, radius {radius}, props {props}, after life {late}, respawn item {again}";
    }

    /// <summary>
    ///     Shoots one Explosive Arrow from the local player's eyes straight at the nearest object of this prefab within
    ///     40 m (a creature's centre or a piece's middle). Returns "shot at D m" or why not.
    /// </summary>
    [TestHook("GunPowdered.shootExplosiveArrowAt")]
    private static string ShootAt(string prefab)
    {
        Player p = Player.m_localPlayer;
        GameObject flightPrefab = ExplosiveArrowSetup.Projectile;
        if (p == null || flightPrefab == null || ExplosiveArrowSetup.Item == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "ExplosiveArrowTestHooks.ShootAt: returns \"no player or no arrow\" because p == null || " +
                        "flightPrefab == null || ExplosiveArrowSetup.Item == null (line 44)");
            }

            return "no player or no arrow";
        }

        Vector3 from = p.GetEyePoint() + p.transform.forward * 0.6f;
        Vector3? target = Nearest(prefab, from);
        if (!target.HasValue)
        {
            string shootAt = "no " + prefab + " within 40 m";
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"ExplosiveArrowTestHooks.ShootAt: returns {shootAt} because !target.HasValue (line 47)");
            }

            return shootAt;
        }

        Vector3 dir = (target.Value - from).normalized;
        GameObject arrow = Object.Instantiate(flightPrefab, from, Quaternion.LookRotation(dir));
        Projectile flight = arrow.GetComponent<Projectile>();
        ItemDrop.ItemData ammo = ExplosiveArrowSetup.Item.GetComponent<ItemDrop>().m_itemData.Clone();
        var hit = new HitData { m_damage = ammo.m_shared.m_damages, m_skill = Skills.SkillType.Bows };
        flight.Setup(p, dir * ShotSpeed, -1f, hit, null, ammo);
        _shotAt = Time.time;
        float d = Vector3.Distance(from, target.Value);
        ModLog.Info("ExplosiveArrowTestHooks: shot at " + prefab + " " + d.ToString("0.0") + " m away");
        return "shot at " + d.ToString("0") + " m";
    }

    /// <summary>True when an Explosive Arrow burst exists that was made after the last test shot.</summary>
    [TestHook("GunPowdered.explosiveArrowBurstSeen")]
    private static bool BurstSeen()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("ExplosiveArrowTestHooks.BurstSeen()");
        }

        foreach (Aoe a in Object.FindObjectsByType<Aoe>(FindObjectsSortMode.None))
        {
            if (a.name.StartsWith(ExplosiveArrowSetup.ExplosionId) && Time.time - _shotAt < ShotSeconds)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "ExplosiveArrowTestHooks.BurstSeen: returns true because " +
                            "a.name.StartsWith(ExplosiveArrowSetup.ExplosionId) && Time.time - _shotAt < 6f (line 66)");
                }

                return true;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose("ExplosiveArrowTestHooks.BurstSeen: returns false (line 67)");
        }

        return false;
    }

    /// <summary>
    ///     Places a piece prefab on the ground <paramref name="metres" /> in front of the local player, facing them.
    ///     Returns "placed &lt;prefab&gt;".
    /// </summary>
    [TestHook("GunPowdered.placePieceAhead")]
    private static string PlacePieceAhead(string prefab, double metres)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExplosiveArrowTestHooks.PlacePieceAhead(prefab={prefab}, metres={metres})");
        }

        Player p = Player.m_localPlayer;
        GameObject source = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        if (p == null || source == null)
        {
            string placePieceAheadResult = "no player or no prefab " + prefab;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"ExplosiveArrowTestHooks.PlacePieceAhead: returns {placePieceAheadResult} because p == null || " +
                        $"source == null (line 79)");
            }

            return placePieceAheadResult;
        }

        Vector3 at = p.transform.position + p.transform.forward * (float)metres;
        float ground;
        if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(at, out ground))
        {
            at.y = ground;
        }

        GameObject go = Object.Instantiate(source, at, Quaternion.LookRotation(-p.transform.forward));
        if (go != null)
        {
            Placed.Add(go);
        }

        string placePieceAheadValue = go != null ? "placed " + prefab : "could not place " + prefab;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExplosiveArrowTestHooks.PlacePieceAhead: returns {placePieceAheadValue} (line 85)");
        }

        return placePieceAheadValue;
    }

    /// <summary>Removes what placePieceAhead placed. Returns "removed N".</summary>
    [TestHook("GunPowdered.removePiecesAhead")]
    private static string RemovePiecesAhead(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExplosiveArrowTestHooks.RemovePiecesAhead(prefab={prefab})");
        }

        int n = 0;
        foreach (GameObject go in Placed)
        {
            if (go == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "ExplosiveArrowTestHooks.RemovePiecesAhead: skips to the next item (continue) because go == " +
                            "null (line 96)");
                }

                continue;
            }

            ZNetView nv = go.GetComponent<ZNetView>();
            if (nv != null && nv.IsValid())
            {
                nv.ClaimOwnership();
                ZNetScene.instance.Destroy(go);
            }
            else
            {
                Object.Destroy(go);
            }

            n++;
        }

        Placed.Clear();
        string removePiecesAheadResult = "removed " + n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"ExplosiveArrowTestHooks.RemovePiecesAhead: returns {removePiecesAheadResult} (line 103)");
        }

        return removePiecesAheadResult;
    }

    private static Vector3? Nearest(string prefab, Vector3 from)
    {
        if (RuleLog.Due("ExplosiveArrowTestHooks.Nearest", RuleLog.StatusSeconds))
        {
            ModLog.Every("ExplosiveArrowTestHooks.Nearest", RuleLog.StatusSeconds,
                $"ExplosiveArrowTestHooks.Nearest(prefab={prefab}, from={from})");
        }

        Vector3? best = null;
        float bestDist = 40f;
        foreach (ZNetView v in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
        {
            if (Utils.GetPrefabName(v.gameObject) != prefab)
            {
                if (RuleLog.Due("ExplosiveArrowTestHooks.Nearest:113", RuleLog.StatusSeconds))
                {
                    ModLog.Every("ExplosiveArrowTestHooks.Nearest:113", RuleLog.StatusSeconds,
                        "ExplosiveArrowTestHooks.Nearest: skips to the next item (continue) because " +
                            "Utils.GetPrefabName(v.gameObject) != prefab (line 113)");
                }

                continue;
            }

            Character c = v.GetComponent<Character>();
            Vector3 at = c != null ? c.GetCenterPoint() : v.transform.position + Vector3.up;
            float d = Vector3.Distance(from, at);
            if (d < bestDist)
            {
                best = at;
                bestDist = d;
            }
        }

        Vector3? nearestResult = best;
        if (RuleLog.Due("ExplosiveArrowTestHooks.Nearest:119", RuleLog.StatusSeconds))
        {
            ModLog.Every("ExplosiveArrowTestHooks.Nearest:119", RuleLog.StatusSeconds,
                $"ExplosiveArrowTestHooks.Nearest: returns {nearestResult} (line 119)");
        }

        return nearestResult;
    }
}
