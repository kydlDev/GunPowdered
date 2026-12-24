// Roll.cs - Dice for the pure rules. The caller draws one number in [0, 1) per decision (the game ...

namespace GunPowdered.Core;

/// <summary>
///     Dice for the pure rules. The caller draws one number in [0, 1) per decision (the game adapter passes a seeded
///     generator, tests pass fixed numbers), so every branch of a rule is reproducible. Pure: no Unity / Valheim types.
/// </summary>
internal static class Roll
{
    private const double JustBelowOne = 0.9999999999d;

    /// <summary>
    ///     True when the drawn number falls inside the probability. Expected outcome: 0 never hits, 1 always hits.
    /// </summary>
    internal static bool Chance(double probability, double roll01)
    {
        if (RuleLog.Take("Roll.Chance", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Roll.Chance", RuleLog.StatusSeconds,
                $"Roll.Chance(probability={RuleLog.Shown(probability)}, roll01={RuleLog.Shown(roll01)})");
        }

        return roll01 < probability;
    }

    /// <summary>
    ///     A whole number between min and max, both inclusive, spread evenly. A draw of exactly 1 (or more) lands on
    ///     max, a draw below 0 on min, so a generator that returns an edge value cannot leave the range. Expected
    ///     outcome: result is inside [min, max].
    /// </summary>
    internal static int IntInclusive(int min, int max, double roll01)
    {
        if (RuleLog.Take("Roll.IntInclusive", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Roll.IntInclusive", RuleLog.StatusSeconds,
                $"Roll.IntInclusive(min={RuleLog.Shown(min)}, max={RuleLog.Shown(max)}, " +
                $"roll01={RuleLog.Shown(roll01)})");
        }

        // Stryker disable once Equality : max == min gives min on both paths (the formula adds (int)(r * 1) = 0 for
        // every r below 1)
        if (max <= min)
        {
            int intInclusive = min;
            if (RuleLog.Take("Roll.IntInclusive:24", RuleLog.StatusSeconds))
            {
                RuleLog.Every("Roll.IntInclusive:24", RuleLog.StatusSeconds,
                    $"Roll.IntInclusive: returns {intInclusive} because max <= min (line 24)");
            }

            return intInclusive;
        }

        // Stryker disable once Equality : roll01 == 0 maps to 0 on both paths
        double clamped;
        if (roll01 < 0d)
        {
            clamped = 0d;
        }
        else if (roll01 >= 1d)
        {
            clamped = JustBelowOne;
        }
        else
        {
            clamped = roll01;
        }

        int intInclusiveResult = min + (int)(clamped * (max - min + 1));
        if (RuleLog.Take("Roll.IntInclusive:27", RuleLog.StatusSeconds))
        {
            RuleLog.Every("Roll.IntInclusive:27", RuleLog.StatusSeconds,
                $"Roll.IntInclusive: returns {intInclusiveResult} (line 27)");
        }

        return intInclusiveResult;
    }
}
