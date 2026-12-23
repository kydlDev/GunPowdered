// ExplosiveArrowSetup.cs - The Explosive Arrow as real ammunition (D-100): the item is cloned from the vanilla ...

using System.Linq;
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
        bool made = false;
        if (baseFlight != null)
        {
            MakeParts(baseFlight);
            made = ArrowLook(itemPrefab, Projectile) && Apply();
        }
        else
        {
            ModLog.Error("ExplosiveArrowSetup: the arrow has no vanilla flight to copy (item " + (drop != null)
                + ") - it cannot be shot");
        }

        ModLog.Verbose($"ExplosiveArrowSetup.Configure: flight {Projectile != null}, burst {Explosion != null}, look " +
                       $"and values applied {made}");
        return Projectile != null && Explosion != null && made;
    }

    private static void MakeParts(GameObject baseFlight)
    {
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

        ModLog.Verbose($"ExplosiveArrowSetup.MakeParts: from {baseFlight.name}, flight {Projectile != null}, burst " +
                       (Explosion != null));
    }

    /// <summary>
    ///     Puts the Tunables on the arrow, its flight and its burst. Expected outcome: the three prefabs carry the
    ///     current values.
    /// </summary>
    internal static bool Apply()
    {
        Projectile flight = Projectile != null ? Projectile.GetComponent<Projectile>() : null;
        Aoe blast = Explosion != null ? Explosion.GetComponent<Aoe>() : null;
        bool ready = Item != null && flight != null && blast != null;
        if (ready)
        {
            ItemDrop.ItemData.SharedData shared = Item.GetComponent<ItemDrop>().m_itemData.m_shared;
            shared.m_damages = new HitData.DamageTypes { m_pierce = ModSettings.ExplosiveArrowPierce.Value };
            shared.m_attack.m_attackProjectile = Projectile; // a bow shoots the flight of its ammunition
            ShapeFlight(flight);
            ShapeBlast(blast);
        }

        ModLog.Verbose($"ExplosiveArrowSetup.Apply: returns {ready}");
        return ready;
    }

    private static void ShapeFlight(Projectile flight)
    {
        flight.m_spawnOnHit = Explosion;
        flight.m_spawnOnHitChance = 1f;
        flight.m_spawnCount = 1;
        flight.m_respawnItemOnHit = false; // used up: the burst destroys it
        flight.m_stayAfterHitStatic = false;
        flight.m_stayAfterHitDynamic = false;
        flight.m_spawnOnTtl = false;
        ModLog.Verbose($"ExplosiveArrowSetup.ShapeFlight: {flight.name}");
    }

    private static void ShapeBlast(Aoe blast)
    {
        blast.m_useAttackSettings = false;
        blast.m_radius = ModSettings.ExplosiveArrowRadius.Value;
        blast.m_damage = new HitData.DamageTypes
        {
            m_blunt = ModSettings.ExplosiveArrowBlunt.Value,
            m_fire = BurnRules.Total(ModSettings.ExplosiveArrowFire.Value)
        };
        blast.m_toolTier = 0;

        // buildings, trees and rocks take the normal damage (D-100: only the dynamite is special); no holes in the
        // ground: that is the dynamite's
        blast.m_hitProps = true;
        blast.m_hitTerrain = false;
        blast.m_spawnOnHitTerrain = null;
        blast.m_statusEffect = "";

        // the game's friendly-fire rule: never the archer, not tamed animals / players without PvP
        blast.m_hitOwner = false;
        blast.m_hitFriendly = false;
        blast.m_ignorePVP = false;
        blast.m_hitAfterTtl = false; // hit WITH the burst (the dynamite base would hit only when its 3 s life ends)
        ModLog.Verbose($"ExplosiveArrowSetup.ShapeBlast: {blast.name}, radius {blast.m_radius:0.0} m");
    }

    // the flight shows the arrow's own model (the bundle's gp_model) instead of the iron arrow's
    private static bool ArrowLook(GameObject item, GameObject flightPrefab)
    {
        Transform model = item.transform.Find("gp_model");
        Projectile flight = flightPrefab != null ? flightPrefab.GetComponent<Projectile>() : null;
        bool possible = model != null && flight != null;
        if (possible)
        {
            Transform parent = flight.m_visual != null ? flight.m_visual.transform : flightPrefab.transform;
            if (parent.Find("gp_model") == null)
            {
                PutLook(model, parent);
            }
        }

        ModLog.Verbose($"ExplosiveArrowSetup.ArrowLook: model {model != null}, flight {flight != null}");
        return possible;
    }

    private static void PutLook(Transform model, Transform parent)
    {
        foreach (Renderer r in parent.GetComponentsInChildren<Renderer>(true)
                     .Where(r => r is not ParticleSystemRenderer && r is not TrailRenderer))
        {
            r.enabled = false;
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

        ModLog.Verbose($"ExplosiveArrowSetup.PutLook: the arrow's model is on {parent.name}");
    }

    private static GameObject CloneFirst(string id, string[] bases)
    {
        GameObject clone = bases.Where(b => KyPrefabs.Get(b) != null).Select(b => KyPrefabs.Clone(id, b))
            .FirstOrDefault(made => made != null);
        if (clone == null)
        {
            ModLog.Error("ExplosiveArrowSetup: no vanilla base for " + id);
        }

        ModLog.Verbose($"ExplosiveArrowSetup.CloneFirst: {id}, made {clone != null}");
        return clone;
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
