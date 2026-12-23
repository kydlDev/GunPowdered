// ExplosiveArrowSetup.cs - The Explosive Arrow as real ammunition (D-100): the item is cloned from the vanilla ...

using GunPowdered.Configuration;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.ExplosiveArrows.Infrastructure;

/// <summary>
///     The Explosive Arrow as real ammunition (D-100): the item is cloned from the vanilla Iron Arrow, so any bow
///     shoots it; its flight is a copy of the iron arrow's with the arrow's own model, it is used up on the hit (no
///     arrow to pick up again), and the hit sets off a burst - a copy of the Deep North dynamite's fiery blast without
///     its terrain work. The burst hurts creatures (with their armour) and damages buildings, trees and rocks like any
///     other damage; it follows the game's friendly-fire rule (not the archer, not tamed animals, players only with PvP
///     on).
/// </summary>
internal static class ExplosiveArrowSetup
{
    internal const string ProjectileId = "GP_ExplosiveArrow_projectile", ExplosionId = "GP_ExplosiveArrow_explosion";

    private static readonly string[] ExplosionBases =
        { "bombdynamite_explosion", "bilebomb_explosion", "oozebomb_explosion" };

    /// <summary>The arrow item, its flight and its burst once built (null before / when building failed).</summary>
    internal static GameObject Item { get; private set; }

    internal static GameObject Projectile { get; private set; }

    internal static GameObject Explosion { get; private set; }

    /// <summary>
    ///     Called by the ItemRegistry right after the arrow item exists. Expected outcome: flight + burst registered
    ///     and wired to the arrow.
    /// </summary>
    internal static bool Configure(GameObject itemPrefab)
    {
        Item = itemPrefab;
        ItemDrop drop = itemPrefab.GetComponent<ItemDrop>();
        GameObject baseFlight = drop != null ? drop.m_itemData.m_shared.m_attack.m_attackProjectile : null;
        if (baseFlight == null)
        {
            ModLog.Error($"ExplosiveArrowSetup: the arrow has no vanilla flight to copy - it cannot be shot - " +
                $"itemPrefab={RuleLog.Shown(itemPrefab)}");
            return false;
        }

        if (Projectile == null)
        {
            Projectile = KyPrefabs.Clone(ProjectileId, baseFlight);
        }

        if (Explosion == null)
        {
            Explosion = CloneFirst(ExplosionId, ExplosionBases);
        }

        if (Projectile != null)
        {
            KyPrefabs.Add(Projectile);
        }

        if (Explosion != null)
        {
            StripTerrainWork(Explosion);
            KyPrefabs.Add(Explosion);
        }

        bool look = ArrowLook(itemPrefab, Projectile);
        bool applied = Apply();
        ModLog.Verbose("ExplosiveArrowSetup: configured - flight " + (Projectile != null) + " (from " +
                       baseFlight.name + "), burst " + (Explosion != null) + ", arrow look " + look + ", applied " +
                       applied);
        return Projectile != null && Explosion != null && applied;
    }

    /// <summary>
    ///     Puts the Tunables on the arrow, its flight and its burst. Expected outcome: the three prefabs carry the
    ///     current values.
    /// </summary>
    internal static bool Apply()
    {
        if (RuleLog.Due("ExplosiveArrowSetup.Apply", RuleLog.StatusSeconds))
        {
            ModLog.Every("ExplosiveArrowSetup.Apply", RuleLog.StatusSeconds,
                $"ExplosiveArrowSetup.Apply - tick {System.Environment.TickCount}");
        }

        if (Item == null || Projectile == null || Explosion == null)
        {
            if (RuleLog.Due("ExplosiveArrowSetup.Apply:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("ExplosiveArrowSetup.Apply:1", RuleLog.StatusSeconds,
                    $"ExplosiveArrowSetup.Apply: returns false because Item == null || Projectile == null || " +
                        $"Explosion == null - tick {System.Environment.TickCount}");
            }

            return false;
        }

        ItemDrop.ItemData.SharedData shared = Item.GetComponent<ItemDrop>().m_itemData.m_shared;
        shared.m_damages = new HitData.DamageTypes { m_pierce = ModSettings.ExplosiveArrowPierce.Value };
        shared.m_attack.m_attackProjectile = Projectile; // a bow shoots the flight of its ammunition

        Projectile flight = Projectile.GetComponent<Projectile>();
        if (flight != null)
        {
            flight.m_spawnOnHit = Explosion;
            flight.m_spawnOnHitChance = 1f;
            flight.m_spawnCount = 1;
            flight.m_respawnItemOnHit = false; // used up: the burst destroys it
            flight.m_stayAfterHitStatic = false;
            flight.m_stayAfterHitDynamic = false;
            flight.m_spawnOnTtl = false;
        }

        Aoe blast = Explosion.GetComponent<Aoe>();
        if (blast == null)
        {
            if (RuleLog.Due("ExplosiveArrowSetup.Apply:74", RuleLog.StatusSeconds))
            {
                ModLog.Every("ExplosiveArrowSetup.Apply:74", RuleLog.StatusSeconds,
                    $"ExplosiveArrowSetup.Apply: returns false because blast == null (line 74) - " +
                        $"blast={RuleLog.Shown(blast)}");
            }

            return false;
        }

        blast.m_useAttackSettings = false;
        blast.m_radius = ModSettings.ExplosiveArrowRadius.Value;
        blast.m_damage = new HitData.DamageTypes
        {
            m_blunt = ModSettings.ExplosiveArrowBlunt.Value,
            m_fire = BurnRules.Total(ModSettings.ExplosiveArrowFire.Value)
        };
        blast.m_toolTier = 0;
        blast.m_hitProps =
            true; // buildings, trees and rocks take the normal damage (D-100: only the dynamite is special)
        blast.m_hitTerrain = false; // no holes in the ground: that is the dynamite's
        blast.m_spawnOnHitTerrain = null;
        blast.m_statusEffect = "";
        blast.m_hitOwner = false; // the game's friendly-fire rule: never the archer,
        blast.m_hitFriendly = false; // not tamed animals / players without PvP
        blast.m_ignorePVP = false;
        blast.m_hitAfterTtl = false; // hit WITH the burst (the dynamite base would hit only when its 3 s life ends)
        {
            bool apply = flight != null && blast.m_hitProps &&
                         Mathf.Approximately(blast.m_radius, ModSettings.ExplosiveArrowRadius.Value);
            if (RuleLog.Due("ExplosiveArrowSetup.Apply:87", RuleLog.StatusSeconds))
            {
                ModLog.Every("ExplosiveArrowSetup.Apply:87", RuleLog.StatusSeconds,
                    $"ExplosiveArrowSetup.Apply: returns {apply} (line 87)");
            }

            return apply;
        }
    }

    // the flight shows the arrow's own model (the bundle's gp_model) instead of the iron arrow's
    private static bool ArrowLook(GameObject item, GameObject flightPrefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"ExplosiveArrowSetup.ArrowLook(item={RuleLog.Shown(item)}, " +
                    $"flightPrefab={RuleLog.Shown(flightPrefab)})");
        }

        Transform model = item.transform.Find("gp_model");
        Projectile flight = flightPrefab != null ? flightPrefab.GetComponent<Projectile>() : null;
        if (model == null || flight == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"ExplosiveArrowSetup.ArrowLook: returns false because model == null || flight == null (line 96) " +
                        $"- item={RuleLog.Shown(item)}, flightPrefab={RuleLog.Shown(flightPrefab)}, " +
                        $"model={RuleLog.Shown(model)}, flight={RuleLog.Shown(flight)}");
            }

            return false;
        }

        Transform parent = flight.m_visual != null ? flight.m_visual.transform : flightPrefab.transform;
        if (parent.Find("gp_model") != null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"ExplosiveArrowSetup.ArrowLook: returns true because parent.Find(\"gp_model\") != null (line " +
                        $"98) - item={RuleLog.Shown(item)}, flightPrefab={RuleLog.Shown(flightPrefab)}");
            }

            return true;
        }

        foreach (Renderer r in parent.GetComponentsInChildren<Renderer>(true))
        {
            if (!(r is ParticleSystemRenderer) && !(r is TrailRenderer))
            {
                r.enabled = false;
            }
        }

        GameObject copy = Object.Instantiate(model.gameObject, parent);
        copy.name = "gp_model";
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = Quaternion.identity;
        foreach (Collider c in copy.GetComponentsInChildren<Collider>(true))
        {
            Object.DestroyImmediate(c);
        }

        foreach (Rigidbody rb in copy.GetComponentsInChildren<Rigidbody>(true))
        {
            Object.DestroyImmediate(rb);
        }

        foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = true;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExplosiveArrowSetup.ArrowLook: returns true (line 107) - item={RuleLog.Shown(item)}, " +
                $"flightPrefab={RuleLog.Shown(flightPrefab)}");
        }

        return true;
    }

    private static GameObject CloneFirst(string id, string[] bases)
    {
        foreach (string b in bases)
        {
            if (KyPrefabs.Get(b) == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "ExplosiveArrowSetup.CloneFirst: skips to the next item (continue) because KyPrefabs.Get(b) " +
                            "== null (line 114)");
                }

                continue;
            }

            GameObject clone = KyPrefabs.Clone(id, b);
            if (clone != null)
            {
                GameObject cloneFirst = clone;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        $"ExplosiveArrowSetup.CloneFirst: returns {cloneFirst} because clone != null (line 116)");
                }

                return cloneFirst;
            }
        }

        ModLog.Error("ExplosiveArrowSetup: no vanilla base for " + id);
        return null;
    }

    private static void StripTerrainWork(GameObject explosion)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExplosiveArrowSetup.StripTerrainWork(explosion={RuleLog.Shown(explosion)})");
        }

        foreach (TerrainOp op in explosion.GetComponentsInChildren<TerrainOp>(true))
        {
            Object.DestroyImmediate(op);
        }
    }
}
