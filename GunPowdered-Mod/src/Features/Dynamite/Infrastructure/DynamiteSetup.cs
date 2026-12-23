// DynamiteSetup.cs - Dynamite as the user approved it (D-098 proposal, D-100). The item is held in one hand ...

using System;
using System.Collections;
using System.Text;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Features.Dynamite.Infrastructure;

/// <summary>
///     Dynamite as the user approved it (D-098 proposal, D-100). The item is held in one hand (cloned from the Club,
///     its model under "attach"); the attack button sets one stick down on the ground in front of the player
///     (DynamiteAttackPatch). The stick (GP_DynamiteStick, <see cref="DynamiteCharge" />) is lit with a Torch and blows
///     after 4 s: the blast (a copy of the Deep North dynamite's, its vanilla look and sound) wrecks buildings, rocks,
///     trees and ore deposits with blunt + chop + pickaxe damage up to the iron tier; a second, creature-only part of
///     the same blast does 20 % of that damage ("Creatures take 20% of building damage"); and a round hole is dug where
///     it stood (a copy of the game's own bomb dig, digg_bombdynamite: about 2.5 m wide and 1.5 m deep, the ground
///     painted dirty around it).
/// </summary>
internal static partial class DynamiteSetup
{
    internal const string StickId = "GP_DynamiteStick",
        ExplosionId = "GP_Dynamite_explosion",
        CraterId = "GP_Dynamite_crater";

    internal const string PackChargeId = "GP_DeepNorthPackCharge",
        PackExplosionId = "GP_DeepNorthPack_explosion",
        PackCraterId = "GP_DeepNorthPack_crater";

    private const string ExplosionBase = "bombdynamite_explosion",
        CraterBase = "digg_bombdynamite",
        CreatureChild = "gp_creature_blast";

    /// <summary>
    ///     D-149: the burning fuse's crackle - the game's sfx_FireAddFuel at <see cref="FuseVolume" /> of its volume
    ///     (user: "too loud"), its own network prefab.
    /// </summary>
    internal const string QuietFuseSound = "sfx_gp_fuse_quiet";

    private const float FuseVolume = 0.35f;

    internal static readonly ChargeKind StickKind = new()
    {
        ItemId = GunPowderedPrefabs.Dynamite, ChargeId = StickId, ExplosionId = ExplosionId, CraterId = CraterId,
        Name = "Dynamite",
        Radius = () => ModSettings.DynamiteRadius.Value, Blunt = () => ModSettings.DynamiteDamage.Value,
        Chop = () => ModSettings.DynamiteDamage.Value,
        Pickaxe = () => ModSettings.DynamiteDamage.Value,
        CreatureFirePerSecond = () => ModSettings.DynamiteCreatureFire.Value,
        CraterRadius = () => ModSettings.DynamiteCraterRadius.Value,
        CraterDepth = () => ModSettings.DynamiteCraterDepth.Value, ToolTier = () => ModSettings.DynamiteToolTier.Value
    };

    internal static readonly ChargeKind PackKind = new()
    {
        ItemId = GunPowderedPrefabs.DeepNorthPack, ChargeId = PackChargeId, ExplosionId = PackExplosionId,
        CraterId = PackCraterId, Name = "Deep North Dynamite Pack",
        ShowsTimer = true, ExplosionScale = 3f,
        Radius = () => ModSettings.PackRadius.Value, Blunt = () => ModSettings.PackDamage.Value,
        Chop = () => ModSettings.PackDamage.Value,
        Pickaxe = () => ModSettings.PackPickaxe.Value, CreatureFirePerSecond = () => ModSettings.PackCreatureFire.Value,
        CraterRadius = () => ModSettings.PackCraterRadius.Value, CraterDepth = () => ModSettings.PackCraterDepth.Value,
        ToolTier = () => ModSettings.PackToolTier.Value
    };

    private static readonly ChargeKind[] Kinds = { StickKind, PackKind };

    /// <summary>
    ///     The hand model under the item's "attach" (= RightHand_Attach when held). The vanilla Club's handle runs
    ///     along attach +Z through the origin (radius 0.017), so the fist closes round that axis. The Dynamite model
    ///     stands along its own +Y with its origin at the bottom of the tube (bounds centre (-0.016, 0.152, 0)): turn
    ///     +Y onto +Z (90 deg about X) and move the tube's middle to (0, 0, 0.02), fuse forward. Fitted in
    ///     Valheim-Unity-AssetRipper (scene _GunPowderedPreview/DynamiteGrip, vanilla Player with "Standing Torch Idle
    ///     right" sampled, Club attach as reference).
    /// </summary>
    private static readonly Vector3 HandGripPosition = new(0.016f, 0f, -0.132f), HandGripEuler = new(90f, 0f, 0f);

    /// <summary>
    ///     D-108: the pack hangs below the fist, upright, held by its top strap (model origin = bottom centre, about
    ///     0.3 m tall). First fit, to be checked in game.
    /// </summary>
    private static readonly Vector3 PackGripPosition = new(0f, -0.27f, 0.04f), PackGripEuler = new(0f, 0f, 0f);

    private static float _lastPlaced = -99f;

    /// <summary>
    ///     What the last <see cref="Place" /> returned (read by the TestLab hook that presses the attack button like a
    ///     player).
    /// </summary>
    internal static string LastPlace { get; set; } = "";

    private static readonly Action<Player> StopEmote =
        AccessTools.MethodDelegate<Action<Player>>(AccessTools.Method(typeof(Player), "StopEmote"));

    private static readonly int PlaceMask =
        LayerMask.GetMask("Default", "static_solid", "terrain", "piece", "Default_small", "vehicle");

    internal static GameObject Item => StickKind.Item;
    internal static GameObject Stick => StickKind.Charge;
    internal static GameObject Explosion => StickKind.Explosion;
    internal static GameObject Crater => StickKind.Crater;

    /// <summary>The kind whose charge prefab is <paramref name="chargeId" /> (the stick when unknown).</summary>
    internal static ChargeKind KindOfCharge(string chargeId)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChargeKind.KindOfCharge(chargeId={RuleLog.Shown(chargeId)})");
        }

        foreach (ChargeKind k in Kinds)
        {
            if (k.ChargeId == chargeId)
            {
                if (RuleLog.Due("DynamiteSetup.KindOfCharge:1", RuleLog.StatusSeconds))
                {
                    ModLog.Every("DynamiteSetup.KindOfCharge:1", RuleLog.StatusSeconds,
                        $"DynamiteSetup.KindOfCharge: returns {RuleLog.Shown(k)} because k.ChargeId == chargeId");
                }

                return k;
            }
        }

        ChargeKind kindOfCharge = StickKind;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChargeKind.KindOfCharge: returns {kindOfCharge} (line 64)");
        }

        return kindOfCharge;
    }

    /// <summary>
    ///     Called by the ItemRegistry right after the dynamite item exists. Expected outcome: the stick, the blast and
    ///     the crater exist.
    /// </summary>
    internal static bool Configure(GameObject itemPrefab)
    {
        bool configureResult = ConfigureKind(StickKind, itemPrefab);
        if (RuleLog.Due("DynamiteSetup.Configure:2", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteSetup.Configure:2", RuleLog.StatusSeconds,
                $"DynamiteSetup.Configure: returns {RuleLog.Shown(configureResult)}");
        }

        return configureResult;
    }

    /// <summary>
    ///     D-108: the Deep North Dynamite Pack, set down and lit like a stick. Expected outcome: its charge, blast and
    ///     crater exist.
    /// </summary>
    internal static bool ConfigurePack(GameObject itemPrefab)
    {
        bool configurePackResult = ConfigureKind(PackKind, itemPrefab);
        if (RuleLog.Due("DynamiteSetup.ConfigurePack:4", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteSetup.ConfigurePack:4", RuleLog.StatusSeconds,
                $"DynamiteSetup.ConfigurePack: returns {RuleLog.Shown(configurePackResult)}");
        }

        return configurePackResult;
    }

    private static bool ConfigureKind(ChargeKind kind, GameObject itemPrefab)
    {
        kind.Item = itemPrefab;
        MakeQuietFuseSound();
        ItemDrop.ItemData.SharedData shared = itemPrefab.GetComponent<ItemDrop>().m_itemData.m_shared;
        shared.m_damages = new HitData.DamageTypes(); // held, it is not a club: the attack button sets it down
        shared.m_attack.m_attackStamina = 0f;
        bool hand = AttachHandModel(itemPrefab, kind == StickKind);
        if (kind.Charge == null)
        {
            kind.Charge = MakeCharge(kind, itemPrefab);
        }

        if (kind.Explosion == null)
        {
            kind.Explosion = MakeExplosion(kind);
        }

        if (kind.Crater == null)
        {
            kind.Crater = MakeCrater(kind.CraterId);
        }

        bool listed = ListCrater(ObjectDB.instance); // later ObjectDB rebuilds: DynamiteTerrainPatch
        ModLog.Verbose("DynamiteSetup: " + kind.Name + " crater listed as a terrain operation now " + listed +
                       " (ObjectDB " + (ObjectDB.instance != null) + ")");
        bool applied = ApplyKind(kind);
        ModLog.Verbose("DynamiteSetup: " + kind.Name + " configured - hand model " + hand + ", charge " +
                       (kind.Charge != null) + ", blast " + (kind.Explosion != null) + ", crater " +
                       (kind.Crater != null) + ", applied " + applied);
        return hand && kind.Charge != null && applied;
    }

    /// <summary>
    ///     Puts the Tunables on the blast (both parts) and the crater. Expected outcome: true when both exist and carry
    ///     the values.
    /// </summary>
    internal static bool Apply()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteSetup.Apply - tick {System.Environment.TickCount}");
        }

        // both kinds are set up even when the stick fails, so one broken charge does not hide the other (Sonar S2178:
        // two named results instead of '&')
        bool stickReady = ApplyKind(StickKind);
        bool packReady = PackKind.Explosion == null || ApplyKind(PackKind);
        bool apply = stickReady && packReady;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"DynamiteSetup.Apply: stick {stickReady}, pack {packReady} - returns {RuleLog.Shown(apply)} (line " +
                    $"112)");
        }

        return apply;
    }

    private static bool ApplyKind(ChargeKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChargeKind.ApplyKind(kind={RuleLog.Shown(kind)})");
        }

        if (kind.Explosion == null || kind.Crater == null)
        {
            if (RuleLog.Due("DynamiteSetup.ApplyKind:6", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteSetup.ApplyKind:6", RuleLog.StatusSeconds,
                    $"DynamiteSetup.ApplyKind: returns false because kind.Explosion == null || kind.Crater == null - " +
                        $"kind={RuleLog.Shown(kind)}");
            }

            return false;
        }

        float r = kind.Radius(), blunt = kind.Blunt(), chop = kind.Chop(), pick = kind.Pickaxe();
        float c = DynamiteRules.CreatureDamage(blunt);
        Aoe props = kind.Explosion.GetComponent<Aoe>();
        props.m_useAttackSettings = false;
        props.m_radius = r;
        props.m_damage = new HitData.DamageTypes { m_blunt = blunt, m_chop = chop, m_pickaxe = pick };
        props.m_toolTier = kind.ToolTier();
        props.m_hitCharacters = false; // creatures: the child part below, at a fifth of the damage
        props.m_hitProps = true;
        props.m_hitTerrain = false; // the hole is the crater's work
        props.m_spawnOnHitTerrain = null;
        props.m_hitAfterTtl = false; // with the bang (the base waits for its 3 s life to end)
        props.m_statusEffect = "";

        Transform child = kind.Explosion.transform.Find(CreatureChild);
        Aoe creatures = child != null ? child.GetComponent<Aoe>() : null;
        if (creatures == null)
        {
            if (RuleLog.Due("ChargeKind.ApplyKind:136", RuleLog.StatusSeconds))
            {
                ModLog.Every("ChargeKind.ApplyKind:136", RuleLog.StatusSeconds,
                    $"ChargeKind.ApplyKind: returns false because creatures == null (line 136) - " +
                        $"kind={RuleLog.Shown(kind)}, creatures={RuleLog.Shown(creatures)}");
            }

            return false;
        }

        creatures.m_useAttackSettings = false;
        creatures.m_radius = r;
        creatures.m_damage = new HitData.DamageTypes
        {
            m_blunt = c, m_chop = DynamiteRules.CreatureDamage(chop), m_pickaxe = DynamiteRules.CreatureDamage(pick),
            m_fire = BurnRules.Total(kind.CreatureFirePerSecond())
        }; // D-107: burns on top of the 20 %
        creatures.m_hitCharacters = true;
        creatures.m_hitProps = false;
        creatures.m_hitTerrain = false;
        creatures.m_hitOwner = true; // whoever lit it should run
        creatures.m_hitFriendly = false; // the game's friendly rule: no tamed animals, players only with PvP on
        creatures.m_hitAfterTtl = false;
        creatures.m_hitInterval =
            // ONE hit, like the vanilla blast; the default 1 s re-hit every second of the 3 s life (T-009l: 3 hits =
            // 2.44x, lab a10watch1)
            0f;
        creatures.m_ttl = 0f; // the parent's life ends it
        creatures.m_dodgeable = false;
        creatures.m_blockable = false;

        if (!ShapeCrater(kind.Crater, kind.CraterRadius(), kind.CraterDepth()))
        {
            ModLog.Warn($"ChargeKind.ApplyKind: {kind.Name} crater has no TerrainOp - returns false");
            return false;
        }

        bool approximately = Mathf.Approximately(props.m_radius, r) &&
                             Mathf.Approximately(creatures.m_damage.m_blunt, c);
        if (RuleLog.Due("ChargeKind.ApplyKind:165", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChargeKind.ApplyKind:165", RuleLog.StatusSeconds,
                $"ChargeKind.ApplyKind: returns {approximately} (line 165)");
        }

        return approximately;
    }

    /// <summary>
    ///     Adds the crater prefab to the ObjectDB's terrain operations (list and hash table) once: the game digs only
    ///     with terrain operations it finds by prefab hash (D-103). Expected outcome: true when the hash finds the
    ///     crater.
    /// </summary>
    internal static bool ListCrater(ObjectDB db)
    {
        if (RuleLog.Due("ChargeKind.ListCrater", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChargeKind.ListCrater", RuleLog.StatusSeconds,
                $"ChargeKind.ListCrater(db={RuleLog.Shown(db)})");
        }

        if (db == null || StickKind.Crater == null)
        {
            if (RuleLog.Due("DynamiteSetup.ListCrater:7", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteSetup.ListCrater:7", RuleLog.StatusSeconds,
                    $"DynamiteSetup.ListCrater: returns false because db == null || StickKind.Crater == null - " +
                        $"db={RuleLog.Shown(db)}");
            }

            return false;
        }

        bool all = true;
        foreach (ChargeKind k in Kinds)
        {
            if (k.Crater != null)
            {
                all &= ListOne(db, k.Crater);
            }
        }

        foreach (GameObject extra in ExtraCraters)
        {
            all &= ListOne(db, extra);
        }

        bool listCrater = all;
        if (RuleLog.Due("ChargeKind.ListCrater:178", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChargeKind.ListCrater:178", RuleLog.StatusSeconds,
                $"ChargeKind.ListCrater: returns {listCrater} (line 178)");
        }

        return listCrater;
    }

    private static bool ListOne(ObjectDB db, GameObject crater)
    {
        if (RuleLog.Due("ChargeKind.ListOne", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChargeKind.ListOne", RuleLog.StatusSeconds,
                $"ChargeKind.ListOne(db={RuleLog.Shown(db)}, crater={RuleLog.Shown(crater)})");
        }

        TerrainOp op = crater.GetComponent<TerrainOp>();
        if (op == null)
        {
            if (RuleLog.Due("ChargeKind.ListOne:185", RuleLog.StatusSeconds))
            {
                ModLog.Every("ChargeKind.ListOne:185", RuleLog.StatusSeconds,
                    $"ChargeKind.ListOne: returns false because op == null (line 185) - db={RuleLog.Shown(db)}, " +
                        $"crater={RuleLog.Shown(crater)}, op={RuleLog.Shown(op)}");
            }

            return false;
        }

        if (!db.m_terrainOps.Contains(op))
        {
            db.m_terrainOps.Add(op);
        }

        int hash = Utils.GetPrefabName(crater.name).GetStableHashCode();
        db.m_terrainOpsByHash[hash] = op;
        bool listOne = db.TryGetTerrainOp(hash, out TerrainOp found) && found == op;
        if (RuleLog.Due("ChargeKind.ListOne:189", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChargeKind.ListOne:189", RuleLog.StatusSeconds,
                $"ChargeKind.ListOne: returns {listOne} (line 189)");
        }

        return listOne;
    }

    private static void MakeQuietFuseSound()
    {
        if (KyPrefabs.Get(QuietFuseSound) != null)
        {
            ModLog.Verbose($"DynamiteSetup.MakeQuietFuseSound: already made - returns - tick " +
                $"{System.Environment.TickCount}");
            return;
        }

        GameObject clone = KyPrefabs.Clone(QuietFuseSound, "sfx_FireAddFuel");
        if (clone == null)
        {
            ModLog.Warn($"DynamiteSetup: no vanilla sfx_FireAddFuel - the fuse burns silently - tick " +
                $"{System.Environment.TickCount}");
            return;
        }

        int scaled = 0;
        foreach (ZSFX z in clone.GetComponentsInChildren<ZSFX>(true))
        {
            z.m_minVol *= FuseVolume;
            z.m_maxVol *= FuseVolume;
            scaled++;
        }

        KyPrefabs.Add(clone);
        ModLog.Verbose("DynamiteSetup.MakeQuietFuseSound: " + QuietFuseSound + " at " + FuseVolume + " x the volume (" +
                       scaled + " sound(s)) - returns");
    }

    /// <summary>True when the player holds dynamite.</summary>
    internal static ItemDrop.ItemData Held(Player player)
    {
        ItemDrop.ItemData heldResult = HeldKind(player, out _);
        if (RuleLog.Due("DynamiteSetup.Held:8", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteSetup.Held:8", RuleLog.StatusSeconds,
                $"DynamiteSetup.Held: returns {RuleLog.Shown(heldResult)}");
        }

        return heldResult;
    }

    /// <summary>
    ///     One kind of charge: the stick (D-100) or the Deep North Dynamite Pack (D-108). Each has its own item, the
    ///     object set down, the blast and the crater; the numbers come from its Tunables at <see cref="Apply" />.
    /// </summary>
    internal sealed class ChargeKind
    {
        internal float ExplosionScale = 1f;
        internal GameObject Item, Charge, Explosion, Crater;
        internal string ItemId, ChargeId, ExplosionId, CraterId, Name;
        internal Func<float> Radius, Blunt, Chop, Pickaxe, CreatureFirePerSecond, CraterRadius, CraterDepth;
        internal bool ShowsTimer; // D-108: a burning pack shows its countdown on screen
        internal Func<int> ToolTier;
    }
}
