// MusketSetup.cs - The Iron Musket as an equippable weapon (D-087 step 1, D-088 step 0): the item is ...

using GunPowdered.Core;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Musket.Infrastructure;

/// <summary>
///     The Iron Musket as an equippable weapon (D-087 step 1, D-088 step 0): the item is cloned from the vanilla
///     Arbalest (two-handed, shoulder-aimed, with the game's reload) and its hand model is the bundle's musket put
///     under the clone's "attach" child, where the game takes what the player holds. The arms get the musket's own
///     poses from MusketRig (D-092); the model sits in the right hand at the pose authored with them. The game's
///     one-bolt reload is switched off: the musket keeps its own 5-cartridge magazine and fires its own bullet
///     (MusketGun, MusketReloader, D-095).
/// </summary>
internal static class MusketSetup
{
    internal const string BulletId = "GP_MusketBullet_projectile";
    private const string BoltItem = "BoltIron";

    private static Vector3 _handPosition =
        new(MusketPoses.GripHold[0], MusketPoses.GripHold[1],
            MusketPoses.GripHold[2]); // authored with the arm poses (D-092)

    private static Vector3 _handEuler = new(MusketPoses.GripHold[3], MusketPoses.GripHold[4], MusketPoses.GripHold[5]);
    private static GameObject _bullet;
    private static bool _bulletLook;
    private static bool _bulletRetried;

    private static bool _hints;

    /// <summary>The musket item prefab once configured (null before).</summary>
    internal static GameObject Item { get; private set; }

    /// <summary>
    ///     The flying bullet prefab (null before Configure or when no vanilla bolt projectile was found). Its look (the
    ///     Iron Bullet model) is put on at the first use, because the Iron Bullet item is registered after the musket.
    /// </summary>
    internal static GameObject Bullet
    {
        get
        {
            if (_bullet == null && !_bulletRetried)
            {
                // one more try at the first use: the vanilla bolt may not have been findable when the musket was set up
                // (2026-11-28, B04 in every GameProbe session)
                _bulletRetried = true;
                _bullet = MakeBullet();
                ModLog.Info("MusketSetup: bullet made at first use: " + (_bullet != null));
            }

            if (_bullet != null && !_bulletLook)
            {
                _bulletLook = BulletLook(_bullet, _bullet.GetComponent<Projectile>());
                ModLog.Verbose("MusketSetup: bullet look " + _bulletLook);
            }

            return _bullet;
        }
    }

    /// <summary>
    ///     Called by the ItemRegistry right after the musket item exists. Expected outcome: true when the hand model
    ///     sits under "attach".
    /// </summary>
    internal static bool Configure(GameObject itemPrefab)
    {
        Item = itemPrefab;
        bool hand = AttachHandModel(itemPrefab);
        bool gun = MakeGun(itemPrefab);
        if (_bullet == null)
        {
            _bullet = MakeBullet();
        }

        AddKeyHints();
        ModLog.Verbose("MusketSetup: configured - hand model " + hand + ", own magazine " + gun + ", bullet " +
                       (_bullet != null));
        return hand && gun && _bullet != null;
    }

    // the key hints at the bottom right while the musket is in hand (user 2026-11-19 12:32: "there is no UI item that
    // tells you how to reload"): the game's own buttons, so they show whatever the player bound
    private static void AddKeyHints()
    {
        if (_hints)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"MusketSetup.AddKeyHints: returns because _hints (line 66) - " +
                               $"_hints={RuleLog.Shown(_hints)}");
            }

            return;
        }

        _hints = KyKeyHints.Add(GunPowderedPrefabs.Musket,
            new KyKeyHint { Button = "Attack", Hint = Loc.Token(MusketRules.HintFire) },
            MusketInput.AimHint ?? // D-155
            new KyKeyHint { Button = "SecondaryAttack", Hint = Loc.Token(MusketRules.HintAim) },
            MusketInput.ReloadHint ??
            new KyKeyHint { Button = "SecondaryAttack", Hint = Loc.Token(MusketRules.HintReload) },
            new KyKeyHint { Button = "Block", Hint = Loc.Token(MusketRules.HintBlock) });
        ModLog.Verbose("MusketSetup: key hints " + _hints);
    }

    // D-095: the musket keeps its own magazine (MusketGun); the Arbalest's one-bolt reload and its bolt ammo are
    // switched off
    private static bool MakeGun(GameObject item)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketSetup.MakeGun(item={RuleLog.Shown(item)})");
        }

        ItemDrop drop = item.GetComponent<ItemDrop>();
        if (drop == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"MusketSetup.MakeGun: returns false because drop == null (line 86) - " +
                               $"item={RuleLog.Shown(item)}, drop={RuleLog.Shown(drop)}");
            }

            return false;
        }

        ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
        shared.m_attack.m_requiresReload = false;
        shared.m_ammoType = "";
        // D-155 (user 2026-11-22): block armour 10 (x1.5 with the Blocking skill), parry bonus 1.5, parry adrenaline
        // 10, block adrenaline 2, no movement penalty
        shared.m_blockPower = MusketRules.BlockPower;
        shared.m_blockPowerPerLevel = MusketRules.BlockPowerPerLevel;
        shared.m_timedBlockBonus = MusketRules.ParryBonus;
        shared.m_perfectBlockAdrenaline = MusketRules.ParryAdrenaline;
        shared.m_blockAdrenaline = MusketRules.BlockAdrenaline;
        shared.m_movementModifier = MusketRules.MovementModifier;
        shared.m_skillType = GunSkills.Muskets; // D-157: the musket's own skill, not Crossbows
        {
            bool makeGun = !shared.m_attack.m_requiresReload;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"MusketSetup.MakeGun: returns {makeGun} (line 98)");
            }

            return makeGun;
        }
    }

    // the bullet: a clone of the vanilla iron bolt's projectile (the game's flight, hit, friendly fire and skill rules)
    // with the Iron Bullet's model
    private static GameObject MakeBullet()
    {
        GameObject bolt = KyPrefabs.Get(BoltItem);
        ItemDrop boltDrop = bolt != null ? bolt.GetComponent<ItemDrop>() : null;
        GameObject baseFlight = boltDrop != null ? boltDrop.m_itemData.m_shared.m_attack.m_attackProjectile : null;
        if (baseFlight == null)
        {
            ModLog.Error("MusketSetup: no vanilla bolt projectile (" + BoltItem + ") - the musket cannot fire");
            return null;
        }

        GameObject clone = KyPrefabs.Clone(BulletId, baseFlight);
        if (clone == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"MusketSetup.MakeBullet: returns null because clone == null (line 113) - " +
                               $"clone={RuleLog.Shown(clone)}");
            }

            return null;
        }

        Projectile flight = clone.GetComponent<Projectile>();
        if (flight != null)
        {
            flight.m_gravity = MusketRules.BulletGravity;
            flight.m_ttl = MusketRules.BulletSeconds;
            flight.m_respawnItemOnHit = false; // a bullet is not picked up again like a bolt
            flight.m_spawnOnHit = null;
            flight.m_stayAfterHitStatic = false;
            flight.m_stayAfterHitDynamic = false;
        }

        KyPrefabs.Add(clone);
        ModLog.Verbose("MusketSetup: " + BulletId + " cloned from " + baseFlight.name + ", projectile " +
                       (flight != null));
        return clone;
    }

    private static bool BulletLook(GameObject clone, Projectile flight)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketSetup.BulletLook(clone={RuleLog.Shown(clone)}, flight={RuleLog.Shown(flight)})");
        }

        GameObject bulletItem = KyPrefabs.Get(GunPowderedPrefabs.IronBullet);
        Transform model = bulletItem != null ? bulletItem.transform.Find("gp_model") : null;
        if (model == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"MusketSetup.BulletLook: returns false because model == null (line 134) - " +
                               $"clone={RuleLog.Shown(clone)}, flight={RuleLog.Shown(flight)}, " +
                               $"model={RuleLog.Shown(model)}");
            }

            return false;
        }

        Transform parent = flight != null && flight.m_visual != null ? flight.m_visual.transform : clone.transform;
        HideOwnLook(parent);

        GameObject copy = Object.Instantiate(model.gameObject, parent);
        copy.name = "gp_model";
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = Quaternion.identity;
        StripPhysics(copy);

        foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = true;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketSetup.BulletLook: returns true (line 144) - clone={RuleLog.Shown(clone)}, " +
                           $"flight={RuleLog.Shown(flight)}");
        }

        return true;
    }

    private static void HideOwnLook(Transform parent)
    {
        foreach (Renderer r in parent.GetComponentsInChildren<Renderer>(true))
        {
            if (!(r is ParticleSystemRenderer))
            {
                r.enabled = false;
            }
        }

        ModLog.Verbose($"MusketSetup.HideOwnLook: renderers under {parent.name} are off");
    }

    private static void StripPhysics(GameObject copy)
    {
        foreach (Collider c in copy.GetComponentsInChildren<Collider>(true))
        {
            Object.DestroyImmediate(c);
        }

        foreach (Rigidbody rb in copy.GetComponentsInChildren<Rigidbody>(true))
        {
            Object.DestroyImmediate(rb);
        }

        ModLog.Verbose($"MusketSetup.StripPhysics: {copy.name} has no collider or body any more");
    }

    /// <summary>
    ///     Moves and turns the hand model on the item prefab (the next equip shows it; pictures decide the numbers).
    ///     Expected outcome: true when the model exists and now sits at the asked pose.
    /// </summary>
    internal static bool SetHandPose(Vector3 position, Vector3 euler)
    {
        _handPosition = position;
        _handEuler = euler;
        Transform copy = Item != null ? Item.transform.Find("attach/gp_model") : null;
        if (copy == null)
        {
            ModLog.Warn($"MusketSetup: no hand model to pose - position={RuleLog.Shown(position)}, " +
                        $"euler={RuleLog.Shown(euler)}");
            return false;
        }

        copy.localPosition = position;
        copy.localEulerAngles = euler;
        ModLog.Verbose("MusketSetup: hand pose " + position.ToString("0.000") + " rotation " + euler.ToString("0.0"));
        return copy.localPosition == position;
    }

    private static bool AttachHandModel(GameObject item)
    {
        Transform attach = item.transform.Find("attach");
        Transform model = item.transform.Find("gp_model");
        if (attach == null || model == null)
        {
            ModLog.Warn("MusketSetup: no hand model - attach " + (attach != null) + ", bundle model " +
                        (model != null));
            return false;
        }

        if (attach.Find("gp_model") != null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"MusketSetup.AttachHandModel: returns true because attach.Find(\"gp_model\") != null (line 176) " +
                    $"- item={RuleLog.Shown(item)}");
            }

            return true;
        }

        foreach (Renderer old in attach.GetComponentsInChildren<Renderer>(true))
        {
            old.enabled = false;
        }

        GameObject copy = Object.Instantiate(model.gameObject, attach);
        copy.name = "gp_model";
        copy.transform.localPosition = _handPosition;
        copy.transform.localEulerAngles = _handEuler;
        copy.transform.localScale = Vector3.one;
        foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = attach.gameObject.layer;
        }

        foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = true;
        }

        ModLog.Verbose("MusketSetup: hand model under attach (" + attach.childCount +
                       " children), the vanilla look hidden");
        return attach.Find("gp_model") != null;
    }
}
