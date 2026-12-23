// GrenadeSetup.cs - Builds the Spiked Grenade's own flight and blast prefabs (D-046: own prefabs, cloned ...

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
///     Builds the Spiked Grenade's own flight and blast prefabs (D-046: own prefabs, cloned from vanilla bases) and
///     keeps the item, the flight and the blast on the approved numbers (D-047, Tunables). The item itself is cloned
///     from the vanilla Ooze Bomb by the ItemRegistry (its throw_bomb attack).
/// </summary>
internal static class GrenadeSetup
{
    private const float BallRadius = 0.12f;
    private const float BallMass = 2f;
    private const float BallAngularDamping = 5f;
    private const int FuseIndex = 2;
    private const int RadiusIndex = 3;
    private const int BluntIndex = 4;
    private const int PierceIndex = 5;
    private const int FireIndex = 6;
    private const int RecoilIndex = 7;
    private const int DragIndex = 8;
    private const int PickaxeIndex = 9;
    private const int ToolTierIndex = 10;
    private const int CraterRadiusIndex = 11;
    private const int CraterDepthIndex = 12;

    internal const string ProjectileId = "GP_SpikedGrenade_projectile";
    internal const string ExplosionId = "GP_SpikedGrenade_explosion";

    /// <summary>
    ///     D-182: the grenade's hole in the ground (a crater terrain operation like the dynamite's, made by
    ///     DynamiteSetup).
    /// </summary>
    internal const string CraterId = "GP_SpikedGrenade_crater";

    /// <summary>D-157: the landed grenade whose fuse burns before the blast.</summary>
    internal const string LandedId = "GP_SpikedGrenade_landed";

    /// The pot's centre above its bottom (the model's origin), so the hand copy sits where the vanilla bomb's ball was.
    private const float PotCentreHeight = 0.065f;

    // the vanilla bases: the Ooze Bomb's flight (gravity 10, no bounce) and the Deep North dynamite's fiery blast (not
    // the ooze's green poison cloud)
    private static readonly string[] ProjectileBases = { "oozebomb_projectile", "bilebomb_projectile" };

    private static readonly string[] ExplosionBases =
        { "bombdynamite_explosion", "bilebomb_explosion", "oozebomb_explosion" };

    // the values last put on the prefabs and the ones now asked for (filled in place: no allocation in the per-frame
    // check)
    private static readonly float[] Applied = new float[13], Wanted = new float[13];
    private static bool _everApplied;

    /// <summary>D-182: the crater the burst leaves (GrenadeFuse places it on the ground under the burst).</summary>
    internal static GameObject Crater { get; private set; }

    internal static GameObject Landed { get; private set; }

    /// <summary>
    ///     Test only (TestLab negative test): a drag the flight gets but the drawn arc does not model, so the check
    ///     that the throw follows the arc can be proven to fail. 0 = off (always 0 outside that one test, which resets
    ///     it).
    /// </summary>
    internal static float TestFlightDrag { get; set; }

    /// <summary>The grenade item prefab, its flight and its blast, once built (null before / when building
    /// failed).</summary>
    internal static GameObject Item { get; private set; }

    internal static GameObject Projectile { get; private set; }

    internal static GameObject Explosion { get; private set; }

    /// <summary>
    ///     D-157 (user 2026-11-23: "Add a fuse after landing"): the object a grenade's flight leaves where it ends -
    ///     the grenade model on a small physics body (it drops to the ground when it hit a creature) with the fuse
    ///     (GrenadeFuse). Synced position, not saved with the world. Expected outcome: the prefab.
    /// </summary>
    private static GameObject MakeLanded(GameObject item)
    {
        GameObject landed = KyPrefabs.CreateEmpty(LandedId, true);
        if (landed != null)
        {
            ZNetView nv = landed.GetComponent<ZNetView>();
            if (nv != null)
            {
                nv.m_persistent = false;
            }

            PrefabParts.RemoveAll<Collider>(landed);
            PrefabParts.RemoveAll<Renderer>(landed);
            PrefabParts.RemoveAll<MeshFilter>(landed);
            AddLandedLook(landed, item != null ? item.transform.Find("gp_model") : null);
            AddLandedBody(landed);
            PrefabParts.SetLayer(landed, LayerMask.NameToLayer("item"));
            landed.AddComponent<GrenadeFuse>();
            KyPrefabs.Add(landed);
        }
        else
        {
            ModLog.Warn("GrenadeSetup: the landed grenade " + LandedId + " could not be made - it bursts on impact");
        }

        ModLog.Verbose($"GrenadeSetup.MakeLanded: {LandedId}, made {landed != null}");
        return landed;
    }

    private static void AddLandedLook(GameObject landed, Transform model)
    {
        if (model != null)
        {
            GameObject look = Object.Instantiate(model.gameObject, landed.transform);
            look.name = "gp_model";
            look.transform.localPosition = Vector3.up * PotCentreHeight;
            look.transform.localRotation = Quaternion.identity;
            PrefabParts.RemoveAll<Collider>(look);
            foreach (Renderer r in look.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = true;
            }
        }

        ModLog.Verbose($"GrenadeSetup.AddLandedLook: model there {model != null}");
    }

    /// <summary>It drops and lies where it landed, it does not roll off down a slope.</summary>
    private static void AddLandedBody(GameObject landed)
    {
        SphereCollider ball = landed.AddComponent<SphereCollider>();
        ball.radius = BallRadius;
        ball.center = Vector3.up * BallRadius;
        Rigidbody body = landed.AddComponent<Rigidbody>();
        body.mass = BallMass;
        body.linearDamping = 1f;
        body.angularDamping = BallAngularDamping;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints = RigidbodyConstraints.FreezeRotation;
        ZSyncTransform sync = landed.AddComponent<ZSyncTransform>();
        sync.m_syncPosition = true;
        sync.m_syncRotation = true;
        ModLog.Verbose($"GrenadeSetup.AddLandedBody: {BallMass} kg, radius {BallRadius} m");
    }

    /// <summary>
    ///     Called by the ItemRegistry right after the grenade item exists. Expected outcome: flight + blast registered
    ///     and the item wired to them.
    /// </summary>
    internal static bool Configure(GameObject itemPrefab)
    {
        Item = itemPrefab;
        Explosion = CloneFirst(ExplosionId, ExplosionBases);
        Projectile = CloneFirst(ProjectileId, ProjectileBases);
        if (Explosion != null)
        {
            StripTerrainWork(Explosion);
        }

        bool hand = AttachHandModel(itemPrefab);
        if (Landed == null)
        {
            Landed = MakeLanded(itemPrefab);
        }

        if (Crater == null)
        {
            Crater = DynamiteSetup.OtherCrater(CraterId);
        }

        bool applied = Apply();
        ModLog.Verbose("GrenadeSetup: configured - item " + (Item != null) + ", projectile " + (Projectile != null) +
                       ", explosion " + (Explosion != null) + ", values applied " + applied + ", hand model " + hand);
        return Item != null && Projectile != null && Explosion != null && applied;
    }

    /// <summary>
    ///     Applies the values when any of them changed since the last time (one string compare; called every frame
    ///     while a grenade is held). A throw that left with older values than the arc showed landed 6 m short (run
    ///     gren2: gravity reset 1 s before the throw, applied only every 5 s). Expected outcome: the prefabs carry the
    ///     current values (true), also when nothing had to change.
    /// </summary>
    internal static bool ApplyIfChanged()
    {
        if (RuleLog.Due("GrenadeSetup.ApplyIfChanged", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeSetup.ApplyIfChanged", RuleLog.StatusSeconds,
                $"GrenadeSetup.ApplyIfChanged - tick {System.Environment.TickCount}");
        }

        Read(Wanted);
        bool same = _everApplied;
        for (int i = 0; same && i < Wanted.Length; i++)
        {
            same = Wanted[i].CompareTo(Applied[i]) == 0;
        }

        bool applyIfChanged = same ? Item != null : Apply();
        if (RuleLog.Due("GrenadeSetup.ApplyIfChanged:112", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeSetup.ApplyIfChanged:112", RuleLog.StatusSeconds,
                $"GrenadeSetup.ApplyIfChanged: returns {applyIfChanged} (line 112)");
        }

        return applyIfChanged;
    }

    private static void Read(float[] into)
    {
        if (RuleLog.Due("GrenadeSetup.Read", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeSetup.Read", RuleLog.StatusSeconds, $"GrenadeSetup.Read(into={RuleLog.Shown(into)})");
        }

        into[0] = ModSettings.GrenadeSpeed.Value;
        into[1] = ModSettings.GrenadeGravity.Value;
        into[FuseIndex] = ModSettings.GrenadeFuseSeconds.Value;
        into[RadiusIndex] = ModSettings.GrenadeRadius.Value;
        into[BluntIndex] = ModSettings.GrenadeBlunt.Value;
        into[PierceIndex] = ModSettings.GrenadePierce.Value;
        into[FireIndex] = ModSettings.GrenadeFire.Value;
        into[RecoilIndex] = ModSettings.GrenadeRecoil.Value;
        into[DragIndex] = TestFlightDrag;
        into[PickaxeIndex] = ModSettings.GrenadePickaxe.Value;
        into[ToolTierIndex] = ModSettings.GrenadeToolTier.Value;
        into[CraterRadiusIndex] = ModSettings.GrenadeCraterRadius.Value;
        into[CraterDepthIndex] = ModSettings.GrenadeCraterDepth.Value;
    }

    /// <summary>
    ///     Puts the Tunables (D-047) on the item's attack, the flight and the blast (PROJECT_RULES 17). Expected
    ///     outcome: the three prefabs carry the current values.
    /// </summary>
    internal static bool Apply()
    {
        if (Item == null || Projectile == null || Explosion == null)
        {
            if (RuleLog.Due("GrenadeSetup.Apply:134", RuleLog.StatusSeconds))
            {
                ModLog.Every("GrenadeSetup.Apply:134", RuleLog.StatusSeconds,
                    "GrenadeSetup.Apply: returns false because _item == null || _projectile == null || _explosion == " +
                        "null (line 134)");
            }

            return false;
        }

        float speed = ModSettings.GrenadeSpeed.Value;

        ItemDrop.ItemData.SharedData shared = Item.GetComponent<ItemDrop>().m_itemData.m_shared;
        Attack attack = shared.m_attack;
        attack.m_attackProjectile = Projectile;
        attack.m_projectileVel = speed;
        attack.m_projectileVelMin = speed;
        attack.m_projectileAccuracy = 0f; // no random spread: the throw follows the drawn arc exactly
        attack.m_projectileAccuracyMin = 0f;
        attack.m_randomVelocity = false;
        attack.m_launchAngle = 0f;
        attack.m_recoilPushback = ModSettings.GrenadeRecoil.Value;
        shared.m_damages =
            new HitData.DamageTypes(); // the damage is the blast's; the Ooze Bomb's own poison must not ride along
        shared.m_attackStatusEffect = null;

        Projectile flight = Projectile.GetComponent<Projectile>();
        flight.m_gravity = ModSettings.GrenadeGravity.Value;
        flight.m_drag = TestFlightDrag; // 0 in play; the arc assumes no drag
        flight.m_bounce = false;
        flight.m_ttl = ModSettings.GrenadeFuseSeconds.Value;
        flight.m_spawnOnTtl = true; // a grenade that hits nothing still bursts at the end of its fuse
        flight.m_spawnOnHit =
            Landed != null ? Landed : Explosion; // D-157: it lands and its fuse burns (GrenadeFuse), then bursts
        flight.m_spawnOffset =
            // the Ooze Bomb bursts 1 m back along its flight (0, 0, -1): 0.76 m short of the drawn ring (run gren1)
            Vector3.zero;
        flight.m_statusEffect = "";

        Aoe blast = Explosion.GetComponent<Aoe>();
        blast.m_useAttackSettings = false;
        blast.m_radius = ModSettings.GrenadeRadius.Value;
        blast.m_damage = new HitData.DamageTypes
        {
            m_blunt = ModSettings.GrenadeBlunt.Value,
            m_pierce = ModSettings.GrenadePierce.Value,
            m_fire = BurnRules.Total(ModSettings.GrenadeFire.Value),
            m_pickaxe = ModSettings.GrenadePickaxe.Value // D-182 (user 2026-11-24): grenades chip rock and ore a little
        };
        blast.m_toolTier = ModSettings.GrenadeToolTier.Value; // below the dynamite's tier
        blast.m_hitProps =
            true; // buildings, trees and rocks take the normal damage (user D-100: only the dynamite is special)
        blast.m_hitTerrain = false;
        blast.m_spawnOnHitTerrain = null;
        blast.m_statusEffect = "";
        blast.m_hitOwner = true; // the red ring warns of it
        blast.m_hitAfterTtl =
            // hit WITH the burst: the dynamite base hits only when its 3 s life ends (bombdynamite_explosion
            // m_hitAfterTtl 1, D-100)
            false;

        bool hole = DynamiteSetup.ShapeCrater(Crater, ModSettings.GrenadeCraterRadius.Value,
            ModSettings.GrenadeCraterDepth.Value);
        if (!hole)
        {
            ModLog.Warn($"GrenadeSetup: the grenade crater could not be shaped - a burst digs no hole - tick " +
                $"{System.Environment.TickCount}");
        }

        Read(Applied);
        _everApplied = true;
        ModLog.Verbose("GrenadeSetup: applied - speed " + speed + " m/s, gravity " + flight.m_gravity + ", fuse " +
                       flight.m_ttl + " s, burst offset " + flight.m_spawnOffset + ", radius " + blast.m_radius
                       + " m, damage blunt " + blast.m_damage.m_blunt + " pierce " + blast.m_damage.m_pierce +
                       " fire " + blast.m_damage.m_fire + " pickaxe " + blast.m_damage.m_pickaxe + " tier " +
                       blast.m_toolTier + ", hole " + hole + ", recoil " + attack.m_recoilPushback
                       + (TestFlightDrag > 0f ? ", TEST flight drag " + TestFlightDrag : ""));
        bool approximately = IsApplied(attack, speed, blast);
        if (RuleLog.Due("GrenadeSetup.Apply:182", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeSetup.Apply:182", RuleLog.StatusSeconds,
                $"GrenadeSetup.Apply: returns {approximately} (line 182)");
        }

        return approximately;
    }

    private static bool IsApplied(Attack attack, float speed, Aoe blast) =>
        Mathf.Approximately(attack.m_projectileVel, speed) &&
        Mathf.Approximately(blast.m_radius, ModSettings.GrenadeRadius.Value) && blast.m_hitProps;

    private static GameObject CloneFirst(string id, string[] bases)
    {
        foreach (string b in bases)
        {
            if (KyPrefabs.Get(b) == null)
            {
                ModLog.Warn("GrenadeSetup: vanilla base " + b + " for " + id + " not found, trying the next one");
                continue;
            }

            GameObject clone = KyPrefabs.Clone(id, b);
            if (clone == null)
            {
                ModLog.Warn("GrenadeSetup: cloning " + b + " into " + id + " failed");
                continue;
            }

            BundleVisuals.Apply(id, clone);
            KyPrefabs.Add(clone);
            ModLog.Verbose("GrenadeSetup: " + id + " cloned from " + b);
            return clone;
        }

        ModLog.Error("GrenadeSetup: no vanilla base found for " + id + " (" + string.Join(", ", bases) + ")");
        return null;
    }

    /// <summary>
    ///     The game shows only the item's "attach" child in the hand (VisEquipment); BundleVisuals put the bundle model
    ///     at the item's root and hid the Ooze Bomb's own ball, so the hand would be empty. A copy of the model goes
    ///     under "attach", centred where the ball was. Expected outcome: true when "attach" holds the copy (false when
    ///     the item has no "attach" or no bundle model; then the hand shows nothing new).
    /// </summary>
    private static bool AttachHandModel(GameObject item)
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
                    $"GrenadeSetup.AttachHandModel: returns true because attach.Find(\"gp_model\") != null (line " +
                        $"222) - item={RuleLog.Shown(item)}");
            }

            return true;
        }

        Renderer old = attach.GetComponentInChildren<Renderer>(true);
        Vector3 centre = old != null ? attach.InverseTransformPoint(old.transform.position) : Vector3.zero;
        GameObject copy = Object.Instantiate(model.gameObject, attach);
        copy.name = "gp_model";
        copy.transform.localRotation = Quaternion.identity;
        copy.transform.localScale = Vector3.one;
        copy.transform.localPosition = centre - Vector3.up * PotCentreHeight;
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
    private static void StripTerrainWork(GameObject explosion)
    {
        int removed = 0;
        foreach (TerrainOp op in explosion.GetComponentsInChildren<TerrainOp>(true))
        {
            Object.DestroyImmediate(op);
            removed++;
        }

        ModLog.Verbose("GrenadeSetup: " + removed + " terrain op(s) removed from " + explosion.name);
    }

    /// <summary>Is this item a Spiked Grenade (by prefab name).</summary>
    internal static bool IsGrenade(ItemDrop.ItemData item)
    {
        bool isGrenadeResult = item != null && item.m_dropPrefab != null && string.Equals(item.m_dropPrefab.name,
            GunPowderedPrefabs.SpikedGrenade, StringComparison.Ordinal);
        if (RuleLog.Due("GrenadeSetup.IsGrenade:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeSetup.IsGrenade:1", RuleLog.StatusSeconds,
                $"GrenadeSetup.IsGrenade: returns {RuleLog.Shown(isGrenadeResult)}");
        }

        return isGrenadeResult;
    }
}
