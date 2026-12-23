// CannonAmmoRules.cs - Which cannon ball a cannon takes (D-145), pure. Every ball has a tier: the Iron Cannon ...

using GunPowdered.Core;

namespace GunPowdered.Features.Cannon.Domain;

/// <summary>
///     Which cannon ball a cannon takes (D-145), pure. Every ball has a tier: the Iron Cannon Ball 1, the Flametal
///     Cannon Ball 2. A cannon takes every ball of its lowest tier or higher: the Hand Cannon Iron or better, the
///     Mobile Cannon Flametal or better. When a player carries several balls the cannon takes, loading uses the
///     lowest-tier one (the better balls are kept for where only they fit; Claude's choice, D-145).
/// </summary>
internal static class CannonAmmoRules
{
    internal const int IronTier = 1, FlametalTier = 2;
    internal const int HandCannonMinTier = IronTier, MobileCannonMinTier = FlametalTier;

    /// <summary>The balls from the lowest tier up: the index + 1 is the tier.</summary>
    internal static readonly string[] Balls = { GunPowderedPrefabs.CannonBall, GunPowderedPrefabs.FlametalCannonBall };

    /// <summary>The tier of a ball prefab, 0 when it is no cannon ball.</summary>
    internal static int TierOf(string ball)
    {
        if (RuleLog.Take("CannonAmmoRules.TierOf", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonAmmoRules.TierOf", RuleLog.StatusSeconds,
                $"CannonAmmoRules.TierOf(ball={RuleLog.Shown(ball)})");
        }

        int tier = 0;
        for (int i = 0; i < Balls.Length; i++)
        {
            if (Balls[i] == ball)
            {
                tier = i + 1;
            }
        }

        int tierOf = tier;
        if (RuleLog.Take("CannonAmmoRules.TierOf:25", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonAmmoRules.TierOf:25", RuleLog.StatusSeconds,
                $"CannonAmmoRules.TierOf: returns {tierOf} (line 25)");
        }

        return tierOf;
    }

    /// <summary>A cannon whose lowest tier is <paramref name="minTier" /> takes this ball.</summary>
    internal static bool Takes(int minTier, string ball)
    {
        if (RuleLog.Take("CannonAmmoRules.Takes", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonAmmoRules.Takes", RuleLog.StatusSeconds,
                $"CannonAmmoRules.Takes(minTier={RuleLog.Shown(minTier)}, ball={RuleLog.Shown(ball)})");
        }

        int tier = TierOf(ball);
        bool takesResult = tier > 0 && tier >= minTier;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"CannonAmmoRules.Takes: returns {takesResult} (line 33)");
        }

        return takesResult;
    }

    /// <summary>
    ///     The ball a load uses: the lowest-tier ball of <paramref name="minTier" /> or higher that the player carries.
    ///     <paramref name="carried" /> holds how many of each ball of <see cref="Balls" /> the player carries, in the
    ///     same order. Expected outcome: the prefab, or null when none fits.
    /// </summary>
    internal static string Choose(int minTier, int[] carried)
    {
        if (RuleLog.Take("CannonAmmoRules.Choose", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonAmmoRules.Choose", RuleLog.StatusSeconds,
                $"CannonAmmoRules.Choose(minTier={RuleLog.Shown(minTier)}, carried={RuleLog.Shown(carried)})");
        }

        string chosen = null;
        for (int i = Balls.Length - 1; i >= 0; i--)
        {
            if (i + 1 >= minTier && carried != null && i < carried.Length && carried[i] > 0)
            {
                chosen = Balls[i];
            }
        }

        string choose = chosen;
        if (RuleLog.Take("CannonAmmoRules.Choose:46", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonAmmoRules.Choose:46", RuleLog.StatusSeconds,
                $"CannonAmmoRules.Choose: returns {choose} (line 46)");
        }

        return choose;
    }

    /// <summary>
    ///     How many balls the player carries that a cannon of <paramref name="minTier" /> takes (for the "you need a
    ///     ball" check).
    /// </summary>
    internal static int CountTaken(int minTier, int[] carried)
    {
        if (RuleLog.Take("CannonAmmoRules.CountTaken", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonAmmoRules.CountTaken", RuleLog.StatusSeconds,
                $"CannonAmmoRules.CountTaken(minTier={RuleLog.Shown(minTier)}, carried={RuleLog.Shown(carried)})");
        }

        int n = 0;
        for (int i = 0; i < Balls.Length; i++)
        {
            if (i + 1 >= minTier && carried != null && i < carried.Length && carried[i] > 0)
            {
                n += carried[i];
            }
        }

        int countTaken = n;
        if (RuleLog.Take("CannonAmmoRules.CountTaken:56", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonAmmoRules.CountTaken:56", RuleLog.StatusSeconds,
                $"CannonAmmoRules.CountTaken: returns {countTaken} (line 56)");
        }

        return countTaken;
    }

    /// <summary>
    ///     The ball that comes back from a loaded cannon: the stored one, or the Iron Cannon Ball for a cannon loaded
    ///     before D-145 (nothing stored).
    /// </summary>
    internal static string LoadedOrOld(string stored)
    {
        if (RuleLog.Take("CannonAmmoRules.LoadedOrOld", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonAmmoRules.LoadedOrOld", RuleLog.StatusSeconds,
                $"CannonAmmoRules.LoadedOrOld(stored={RuleLog.Shown(stored)})");
        }

        return TierOf(stored) > 0 ? stored : GunPowderedPrefabs.CannonBall;
    }
}
