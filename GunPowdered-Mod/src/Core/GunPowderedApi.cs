// GunPowderedApi.cs - The public API of GunPowdered (D-006), for other mods. Reference GunPowdered.dll and ...

using System;
using System.Collections.Generic;
using System.Linq;
using GunPowdered.Core;
using GunPowdered.Features.Guano.Domain;
using GunPowdered.Features.Gunpowder.Domain;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Features.Saltpeter.Domain;
using GunPowdered.Features.Water.Domain;
using KydlCore.Core;

namespace GunPowdered;

/// <summary>
///     The public API of GunPowdered (D-006), for other mods. Reference GunPowdered.dll and call these static members;
///     nothing here needs the game to be running, so a mod can use it from its own Awake. Prefab names never change
///     after the first release (worlds store them). The weapons part that touches game objects (a musket's load, the
///     shot event) is in src/Integrations/Api/GunPowderedApi.Weapons.cs (D-097).
/// </summary>
public static partial class GunPowderedApi
{
    /// <summary>Bumped when a member is removed or changes meaning; adding members does not change it.</summary>
    internal const int ApiVersion = 1;

    /// <summary>Every prefab name the mod adds.</summary>
    public static IReadOnlyList<string> AllPrefabs { get; } = ItemCatalog.All.Select(i => i.Id).ToList();

    /// <summary>
    ///     The name the player sees for a prefab of this mod, or null when the prefab is not one of ours.
    /// </summary>
    public static string DisplayName(string prefab)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Prefabs.DisplayName(prefab={RuleLog.Shown(prefab)})");
        }

        ItemSpec spec = ItemCatalog.All.FirstOrDefault(i => i.Id == prefab);
        string displayName = spec == null ? null : spec.Name;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Prefabs.DisplayName: returns {displayName} (line 73)");
        }

        return displayName;
    }

    /// <summary>
    ///     Is this prefab one of the three gunpowder ingredients made by this mod or its vanilla partners (Saltpeter,
    ///     Charcoal, Sulfur)?
    /// </summary>
    public static bool IsGunpowderIngredient(string prefab)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Prefabs.IsGunpowderIngredient(prefab={RuleLog.Shown(prefab)})");
        }

        return prefab == Prefabs.Saltpeter || prefab == ItemCatalog.Charcoal || prefab == ItemCatalog.Sulfur;
    }

    /// <summary>
    ///     Gunpowder made from the given ingredients at the default recipe (3 Saltpeter + 1 Charcoal + 1 Sulfur gives
    ///     5).
    /// </summary>
    public static int GunpowderFrom(int saltpeter, int charcoal, int sulfur)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"Prefabs.GunpowderFrom(saltpeter={RuleLog.Shown(saltpeter)}, charcoal={RuleLog.Shown(charcoal)}, " +
                $"sulfur={RuleLog.Shown(sulfur)})");
        }

        int batches = GunpowderRules.Batches(saltpeter, charcoal, sulfur, GunpowderRules.DefaultSaltpeter,
            GunpowderRules.DefaultCharcoal, GunpowderRules.DefaultSulfur);
        int output = GunpowderRules.Output(batches, GunpowderRules.DefaultYield);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Prefabs.GunpowderFrom: returns {output} (line 88)");
        }

        return output;
    }

    /// <summary>
    ///     Saltpeter a Leaching Vat makes from the given guano and water at the default recipe (10 + 10 gives 5 per
    ///     batch).
    /// </summary>
    public static int SaltpeterFrom(int guano, int water)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Prefabs.SaltpeterFrom(guano={RuleLog.Shown(guano)}, water={RuleLog.Shown(water)})");
        }

        int batches = LeachingVatRules.Batches(guano, water, LeachingVatRules.DefaultGuanoPerBatch,
            LeachingVatRules.DefaultWaterPerBatch);
        int saltpeterFrom = LeachingVatRules.Saltpeter(batches, LeachingVatRules.DefaultSaltpeterPerBatch);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Prefabs.SaltpeterFrom: returns {saltpeterFrom} (line 96)");
        }

        return saltpeterFrom;
    }

    /// <summary>
    ///     Water a Rain Barrel holds after the given real-life seconds, starting at <paramref name="current" />
    ///     (default capacity and rate).
    /// </summary>
    public static float RainBarrelWater(float current, float seconds, bool raining, bool covered)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"Prefabs.RainBarrelWater(current={RuleLog.Shown(current)}, seconds={RuleLog.Shown(seconds)}, " +
                $"raining={RuleLog.Shown(raining)}, covered={RuleLog.Shown(covered)})");
        }

        OperationResponse<float> r = RainBarrelRules.Fill(current, RainBarrelRules.DefaultCapacity,
            RainBarrelRules.DefaultRatePerMinute, seconds, raining, covered);
        float rainBarrelWater = r.Status == ResponseStatus.Success ? r.Value : current;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Prefabs.RainBarrelWater: returns {rainBarrelWater} (line 104)");
        }

        return rainBarrelWater;
    }

    /// <summary>
    ///     Rolls how many guano deposits a cave of this kind gets (0 to 3) from a source of numbers in [0, 1).
    /// </summary>
    public static int GuanoDeposits(CaveKind kind, Func<double> next01)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"Musket.GuanoDeposits(kind={RuleLog.Shown(kind)}, next01={RuleLog.Shown(next01)})");
        }

        return GuanoDepositRules.DepositCount(kind, next01);
    }

    /// <summary>
    ///     Prefab names of everything the mod adds (Bat Guano, Saltpeter, Gunpowder, Water, Bucket, ...).
    /// </summary>
    public static class Prefabs
    {
        internal const string BatGuano = GunPowderedPrefabs.BatGuano;
        internal const string Saltpeter = GunPowderedPrefabs.Saltpeter;
        internal const string Gunpowder = GunPowderedPrefabs.Gunpowder;
        internal const string Water = GunPowderedPrefabs.Water;
        internal const string Bucket = GunPowderedPrefabs.Bucket;
        internal const string BucketFull = GunPowderedPrefabs.BucketFull;
        internal const string LeachingVat = GunPowderedPrefabs.LeachingVat;
        internal const string PowderMill = GunPowderedPrefabs.PowderMill;
        internal const string RainBarrel = GunPowderedPrefabs.RainBarrel;
        internal const string GuanoDeposit = GunPowderedPrefabs.GuanoDeposit;
        internal const string SulfurousMud = GunPowderedPrefabs.SulfurousMud;
        internal const string SpikedGrenade = GunPowderedPrefabs.SpikedGrenade;
        internal const string CannonBall = GunPowderedPrefabs.CannonBall;
        internal const string FlametalCannonBall = GunPowderedPrefabs.FlametalCannonBall;
        internal const string Cannon = GunPowderedPrefabs.Cannon;
        internal const string CannonStock = GunPowderedPrefabs.CannonStock;
        internal const string IronMusket = GunPowderedPrefabs.Musket;
        internal const string ExplosiveArrow = GunPowderedPrefabs.ExplosiveArrow;
        internal const string Dynamite = GunPowderedPrefabs.Dynamite;
        internal const string MobileCannon = GunPowderedPrefabs.MobileCannon;
        internal const string AsksvinHarness = GunPowderedPrefabs.AsksvinHarness;
        internal const string Paper = GunPowderedPrefabs.Paper;
        internal const string IronBullet = GunPowderedPrefabs.IronBullet;
        internal const string PaperCartridge = GunPowderedPrefabs.PaperCartridge;
        internal const string DeepNorthPack = GunPowderedPrefabs.DeepNorthPack;
        internal const string LeachBarrel = GunPowderedPrefabs.LeachBarrel;
        internal const string SettlingTank = GunPowderedPrefabs.SettlingTank;
        internal const string BlackMetalBoiler = GunPowderedPrefabs.BlackMetalBoiler;
        internal const string DvergrDripPipes = GunPowderedPrefabs.DvergrDripPipes;
        internal const string FlametalHeater = GunPowderedPrefabs.FlametalHeater;
        internal const string MillGrindstone = GunPowderedPrefabs.MillGrindstone;
        internal const string MillSieve = GunPowderedPrefabs.MillSieve;
        internal const string MillOven = GunPowderedPrefabs.MillOven;
    }

    /// <summary>
    ///     The Iron Musket (D-095, D-097): its magazine and its stats. The members here need no running game; reading
    ///     or setting the load of a musket item and the shot event are in the game-side part of this class.
    /// </summary>
    public static partial class Musket
    {
        /// <summary>The most cartridges a musket holds; a reload never goes above it.</summary>
        internal const int Capacity = MusketRules.Capacity;

        /// <summary>
        ///     Pierce damage of one shot with the Iron Cartridge (before the target's resistances): the musket's part
        ///     plus the cartridge's (D-145).
        /// </summary>
        internal const float BulletPierce = MusketRules.BulletPierce;

        /// <summary>The bullet's speed out of the muzzle (m/s).</summary>
        internal const float BulletSpeed = MusketRules.BulletSpeed;

        /// <summary>The largest random turn of a shot away from the aim, each way (degrees).</summary>
        internal const float BulletSpreadDegrees = MusketRules.BulletSpreadDegrees;

        /// <summary>How long a bullet flies before it is gone (s).</summary>
        internal const float BulletSeconds = MusketRules.BulletSeconds;

        /// <summary>The shortest time between two shots (s).</summary>
        internal const float ShotIntervalSeconds = MusketRules.ShotIntervalSeconds;

        /// <summary>One cartridge goes in per this many seconds of reloading.</summary>
        internal const float ReloadSecondsPerCartridge = MusketRules.ReloadSecondsPerCartridge;

        /// <summary>
        ///     The prefab name of the ammunition the musket loads (shown to players as "Iron Cartridge").
        /// </summary>
        internal const string Ammunition = GunPowderedPrefabs.PaperCartridge;

        /// <summary>
        ///     How many cartridges a reload moves in from <paramref name="carried" />, starting at
        ///     <paramref name="loaded" /> (never above <see cref="Capacity" />).
        /// </summary>
        public static int CartridgesToLoad(int loaded, int carried)
        {
            int cartridgesToLoadResult = MusketRules.CartridgesToLoad(loaded, carried);
            if (RuleLog.Take("Musket.CartridgesToLoad:1", RuleLog.StatusSeconds))
            {
                RuleLog.Every("Musket.CartridgesToLoad:1", RuleLog.StatusSeconds,
                    $"Musket.CartridgesToLoad: returns {RuleLog.Shown(cartridgesToLoadResult)}");
            }

            return cartridgesToLoadResult;
        }
    }
}
