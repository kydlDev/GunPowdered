// LeachingVatRules.cs - The Leaching Vat (D-004, D-014): guano and water go in, saltpeter comes out after one ...

using System;
using GunPowdered.Core;

namespace GunPowdered.Features.Saltpeter.Domain;

/// <summary>
///     The Leaching Vat (D-004, D-014): guano and water go in, saltpeter comes out after one in-game day. Pure: the
///     game adapter passes in the game's own clock (seconds) and the length of a game day, so the timer works across
///     save / load and on the server.
/// </summary>
internal static class LeachingVatRules
{
    internal const int DefaultGuanoPerBatch = 10, DefaultWaterPerBatch = 10, DefaultSaltpeterPerBatch = 5;

    /// Valheim's default day length in seconds (EnvMan.m_dayLengthSec); the adapter passes the live value.
    internal const double DefaultDayLengthSeconds = 1800d;

    /// Wood the hearth burns for one batch (D-024).
    internal const int DefaultFuelPerBatch = 4;

    /// The station's states: idle (less than one base batch inside) or burning (a run is going, D-132). StateDone is
    /// only found in saves from before D-132 (the old 'done, wait for a player' state): the owner moves its Saltpeter
    /// onto the pile and goes on as idle.
    internal const int StateIdle = 0, StateBurning = 1, StateDone = 2;

    /// <summary>
    ///     Can the hearth be lit: the barrel is loaded and the hearth holds enough wood. Expected outcome: false for no
    ///     load, a missing or negative fuel need, or too little wood.
    /// </summary>
    internal static bool CanStart(bool barrelLoaded, int fuel, int fuelPerBatch)
    {
        if (RuleLog.Due("LeachingVatRules.CanStart", RuleLog.StatusSeconds))
        {
            RuleLog.Every("LeachingVatRules.CanStart", RuleLog.StatusSeconds,
                $"LeachingVatRules.CanStart(barrelLoaded={RuleLog.Shown(barrelLoaded)}, fuel={RuleLog.Shown(fuel)}, " +
                    $"fuelPerBatch={RuleLog.Shown(fuelPerBatch)})");
        }

        return barrelLoaded && fuelPerBatch >= 1 && fuel >= fuelPerBatch;
    }

    /// <summary>
    ///     Does the station take one item of this prefab now (D-132: at any time, also during a run, up to what it can
    ///     hold). Expected outcome: Guano / Water / Wood while that slot is below <paramref name="need" />, Refused for
    ///     any other item or a full slot.
    /// </summary>
    internal static Feed Accept(string prefab, VatAmounts have, VatAmounts need)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"VatAmounts.Accept(prefab={RuleLog.Shown(prefab)}, have={RuleLog.Shown(have)}, " +
                    $"need={RuleLog.Shown(need)})");
        }

        if (string.IsNullOrEmpty(prefab))
        {
            const Feed acceptResult2 = Feed.Refused;
            if (RuleLog.Due("LeachingVatRules.Accept:1", RuleLog.StatusSeconds))
            {
                RuleLog.Every("LeachingVatRules.Accept:1", RuleLog.StatusSeconds,
                    $"LeachingVatRules.Accept: returns {RuleLog.Shown(acceptResult2)} because " +
                        $"string.IsNullOrEmpty(prefab)");
            }

            return acceptResult2;
        }

        if (prefab == "GP_BatGuano")
        {
            Feed accept = have.Guano < need.Guano ? Feed.Guano : Feed.Refused;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"VatAmounts.Accept: returns {accept} because prefab == \"GP_BatGuano\" (line 48)");
            }

            return accept;
        }

        if (prefab == "GP_Water")
        {
            Feed acceptResult = have.Water < need.Water ? Feed.Water : Feed.Refused;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"VatAmounts.Accept: returns {acceptResult} because prefab == \"GP_Water\" (line 49)");
            }

            return acceptResult;
        }

        if (prefab == "Wood")
        {
            Feed acceptValue = have.Fuel < need.Fuel ? Feed.Wood : Feed.Refused;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"VatAmounts.Accept: returns {acceptValue} because prefab == \"Wood\" (line 50)");
            }

            return acceptValue;
        }

        const Feed accept2 = Feed.Refused;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"VatAmounts.Accept: returns {accept2} (line 51)");
        }

        return accept2;
    }

    /// <summary>
    ///     The barrel is ready when it holds a whole batch of guano and of water. Expected outcome: false for any
    ///     shortfall or a bad setting.
    /// </summary>
    internal static bool BarrelFull(int guano, int water, int guanoNeed, int waterNeed)
    {
        bool barrelFullResult = guanoNeed >= 1 && waterNeed >= 1 && guano >= guanoNeed && water >= waterNeed;
        if (RuleLog.Due("LeachingVatRules.BarrelFull:3", RuleLog.StatusSeconds))
        {
            RuleLog.Every("LeachingVatRules.BarrelFull:3", RuleLog.StatusSeconds,
                $"LeachingVatRules.BarrelFull: returns {RuleLog.Shown(barrelFullResult)}");
        }

        return barrelFullResult;
    }

    /// <summary>
    ///     How many full batches the loaded guano and water make. Expected outcome: 0 or more; never more than either
    ///     input allows.
    /// </summary>
    internal static int Batches(int guano, int water, int guanoPerBatch, int waterPerBatch)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"VatAmounts.Batches(guano={RuleLog.Shown(guano)}, water={RuleLog.Shown(water)}, " +
                    $"guanoPerBatch={RuleLog.Shown(guanoPerBatch)}, waterPerBatch={RuleLog.Shown(waterPerBatch)})");
        }

        if (guanoPerBatch < 1 || waterPerBatch < 1)
        {
            if (RuleLog.Due("LeachingVatRules.Batches:5", RuleLog.StatusSeconds))
            {
                RuleLog.Every("LeachingVatRules.Batches:5", RuleLog.StatusSeconds,
                    $"LeachingVatRules.Batches: returns 0 because guanoPerBatch < 1 || waterPerBatch < 1 - " +
                        $"guano={RuleLog.Shown(guano)}, water={RuleLog.Shown(water)}, " +
                        $"guanoPerBatch={RuleLog.Shown(guanoPerBatch)}, waterPerBatch={RuleLog.Shown(waterPerBatch)}");
            }

            return 0;
        }

        // a negative amount (bad input) gives 0
        int max = Math.Max(0, Math.Min(guano / guanoPerBatch, water / waterPerBatch));
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"VatAmounts.Batches: returns {max} (line 63)");
        }

        return max;
    }

    /// <summary>
    ///     Saltpeter for a number of batches. Expected outcome: batches x perBatch, 0 for no batches or a negative
    ///     setting.
    /// </summary>
    internal static int Saltpeter(int batches, int saltpeterPerBatch)
    {
        if (RuleLog.Due("VatAmounts.Saltpeter", RuleLog.StatusSeconds))
        {
            RuleLog.Every("VatAmounts.Saltpeter", RuleLog.StatusSeconds,
                $"VatAmounts.Saltpeter(batches={RuleLog.Shown(batches)}, " +
                    $"saltpeterPerBatch={RuleLog.Shown(saltpeterPerBatch)})");
        }

        return batches < 1 || saltpeterPerBatch < 1 ? 0 : batches * saltpeterPerBatch;
    }

    /// <summary>
    ///     The game-clock second at which a batch started at startSeconds is done. Expected outcome: startSeconds +
    ///     days x dayLengthSeconds.
    /// </summary>
    internal static double ReadyAt(double startSeconds, double dayLengthSeconds, double days)
    {
        if (RuleLog.Due("VatAmounts.ReadyAt", RuleLog.StatusSeconds))
        {
            RuleLog.Every("VatAmounts.ReadyAt", RuleLog.StatusSeconds,
                $"VatAmounts.ReadyAt(startSeconds={RuleLog.Shown(startSeconds)}, " +
                    $"dayLengthSeconds={RuleLog.Shown(dayLengthSeconds)}, days={RuleLog.Shown(days)})");
        }

        return startSeconds + days * dayLengthSeconds;
    }

    /// <summary>Is the batch done at nowSeconds. A clock that went backwards (a reloaded older save) means not done
    /// yet.</summary>
    internal static bool IsReady(double startSeconds, double nowSeconds, double dayLengthSeconds, double days)
    {
        if (RuleLog.Due("VatAmounts.IsReady", RuleLog.StatusSeconds))
        {
            RuleLog.Every("VatAmounts.IsReady", RuleLog.StatusSeconds,
                $"VatAmounts.IsReady(startSeconds={RuleLog.Shown(startSeconds)}, " +
                    $"nowSeconds={RuleLog.Shown(nowSeconds)}, dayLengthSeconds={RuleLog.Shown(dayLengthSeconds)}, " +
                    $"days={RuleLog.Shown(days)})");
        }

        return nowSeconds >= ReadyAt(startSeconds, dayLengthSeconds, days);
    }

    /// <summary>Seconds left until the batch is done, never below 0. Expected outcome: 0 exactly when
    /// <see cref="IsReady" />.</summary>
    internal static double SecondsLeft(double startSeconds, double nowSeconds, double dayLengthSeconds, double days)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"VatAmounts.SecondsLeft(startSeconds={RuleLog.Shown(startSeconds)}, " +
                    $"nowSeconds={RuleLog.Shown(nowSeconds)}, dayLengthSeconds={RuleLog.Shown(dayLengthSeconds)}, " +
                    $"days={RuleLog.Shown(days)})");
        }

        double left = ReadyAt(startSeconds, dayLengthSeconds, days) - nowSeconds;
        double secondsLeft = Math.Max(0d, left);
        if (RuleLog.Due("VatAmounts.SecondsLeft:92", RuleLog.StatusSeconds))
        {
            RuleLog.Every("VatAmounts.SecondsLeft:92", RuleLog.StatusSeconds,
                $"VatAmounts.SecondsLeft: returns {secondsLeft} (line 92)");
        }

        return secondsLeft;
    }

    /// <summary>Guano and water in the barrel and wood in the hearth (what the station holds, or what one batch
    /// needs).</summary>
    internal readonly record struct VatAmounts
    {
        internal VatAmounts(int guano, int water, int fuel)
        {
            if (RuleLog.Due("VatAmounts.VatAmounts", RuleLog.StatusSeconds))
            {
                RuleLog.Every("VatAmounts.VatAmounts", RuleLog.StatusSeconds,
                    $"VatAmounts.VatAmounts: guano={RuleLog.Shown(guano)}, water={RuleLog.Shown(water)}, " +
                        $"fuel={RuleLog.Shown(fuel)}");
            }

            Guano = guano;
            Water = water;
            Fuel = fuel;
        }

        internal int Guano { get; }
        internal int Water { get; }
        internal int Fuel { get; }
    }

    /// <summary>
    ///     What one fed item is (D-035, like the game's Smelter: one item per request, the owner checks the item and
    ///     the room).
    /// </summary>
    internal enum Feed
    {
        Refused,
        Guano,
        Water,
        Wood
    }
}
