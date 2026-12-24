// RainBarrelRules.cs - The Rain Barrel (D-009, D-010, D-012): fills only while it rains and nothing covers ...

using System;
using KydlCore.Core;

namespace GunPowdered.Features.Water.Domain;

/// <summary>
///     The Rain Barrel (D-009, D-010, D-012): fills only while it rains and nothing covers it, at a fixed rate per
///     REAL-LIFE minute, up to its capacity; the player takes whole units out. Pure: facts in, decision out, no Unity /
///     Valheim / ModLog.
/// </summary>
internal static class RainBarrelRules
{
    internal const float DefaultCapacity = 200f, DefaultRatePerMinute = 5f;

    internal const string Filled = "filled",
        Full = "already full",
        NotRaining = "not raining",
        Covered = "covered by a roof",
        BadInput = "invalid input",
        Empty = "barrel is empty",
        Taken = "taken";

    /// <summary>
    ///     The new content after elapsedSeconds of real time. Expected outcome: Success with a value between the old
    ///     content and the capacity (reason says why it did or did not grow); Rejected for NaN / negative inputs. A
    ///     barrel above its capacity (a lowered setting) is cut to it.
    /// </summary>
    internal static OperationResponse<float> Fill(float current, float capacity, float ratePerMinute,
        float elapsedSeconds, bool isRaining, bool isCovered)
    {
        if (RuleLog.Take("RainBarrelRules.Fill", RuleLog.StatusSeconds))
        {
            RuleLog.Every("RainBarrelRules.Fill", RuleLog.StatusSeconds,
                $"RainBarrelRules.Fill(current={RuleLog.Shown(current)}, capacity={RuleLog.Shown(capacity)}, " +
                $"ratePerMinute={RuleLog.Shown(ratePerMinute)}, elapsedSeconds={RuleLog.Shown(elapsedSeconds)}, " +
                $"isRaining={RuleLog.Shown(isRaining)}, isCovered={RuleLog.Shown(isCovered)})");
        }

        if (!AreUsable(current, capacity, ratePerMinute, elapsedSeconds))
        {
            var fill = OperationResponse<float>.Rejected(BadInput);
            if (RuleLog.Take("RainBarrelRules.Fill:24", RuleLog.StatusSeconds))
            {
                RuleLog.Every("RainBarrelRules.Fill:24", RuleLog.StatusSeconds,
                    $"RainBarrelRules.Fill: returns {fill} (line 24)");
            }

            return fill;
        }

        if (current >= capacity)
        {
            var fillResult = OperationResponse<float>.Success(capacity, Full);
            if (RuleLog.Take("RainBarrelRules.Fill:26", RuleLog.StatusSeconds))
            {
                RuleLog.Every("RainBarrelRules.Fill:26", RuleLog.StatusSeconds,
                    $"RainBarrelRules.Fill: returns {fillResult} because current >= capacity (line 26)");
            }

            return fillResult;
        }

        string dry = WhyDry(isRaining, isCovered);
        if (dry != null)
        {
            var unchanged = OperationResponse<float>.Success(current, dry);
            if (RuleLog.Take("RainBarrelRules.Fill:dry", RuleLog.StatusSeconds))
            {
                RuleLog.Every("RainBarrelRules.Fill:dry", RuleLog.StatusSeconds,
                    $"RainBarrelRules.Fill: returns {unchanged} (no rain gets in)");
            }

            return unchanged;
        }

        float grown = current + ratePerMinute * elapsedSeconds / 60f;
        var success = OperationResponse<float>.Success(Math.Min(grown, capacity), Filled);
        if (RuleLog.Take("RainBarrelRules.Fill:30", RuleLog.StatusSeconds))
        {
            RuleLog.Every("RainBarrelRules.Fill:30", RuleLog.StatusSeconds,
                $"RainBarrelRules.Fill: returns {success} (line 30)");
        }

        return success;
    }

    private static bool AreUsable(float current, float capacity, float ratePerMinute, float elapsedSeconds)
    {
        bool usable = IsUsable(current) && IsUsable(capacity) && IsUsable(ratePerMinute) && IsUsable(elapsedSeconds);
        if (RuleLog.Take("RainBarrelRules.AreUsable", RuleLog.StatusSeconds))
        {
            RuleLog.Every("RainBarrelRules.AreUsable", RuleLog.StatusSeconds,
                $"RainBarrelRules.AreUsable: returns {RuleLog.Shown(usable)}");
        }

        return usable;
    }

    private static string WhyDry(bool isRaining, bool isCovered)
    {
        string raining = isRaining ? null : NotRaining;
        string why = isCovered ? Covered : raining;
        if (RuleLog.Take("RainBarrelRules.WhyDry", RuleLog.StatusSeconds))
        {
            RuleLog.Every("RainBarrelRules.WhyDry", RuleLog.StatusSeconds,
                $"RainBarrelRules.WhyDry: raining {isRaining}, covered {isCovered}, returns {why ?? "null"}");
        }

        return why;
    }

    /// <summary>
    ///     How many whole units come out when the player asks for some. Expected outcome: Success with min(requested,
    ///     whole units inside); Rejected when nothing can be taken (empty barrel, request below 1, bad input).
    /// </summary>
    internal static OperationResponse<int> Take(float current, int requested)
    {
        if (RuleLog.Take("RainBarrelRules.Take", RuleLog.StatusSeconds))
        {
            RuleLog.Every("RainBarrelRules.Take", RuleLog.StatusSeconds,
                $"RainBarrelRules.Take(current={RuleLog.Shown(current)}, requested={RuleLog.Shown(requested)})");
        }

        if (!IsUsable(current) || requested < 1)
        {
            var takeResult = OperationResponse<int>.Rejected(BadInput);
            if (RuleLog.Take("RainBarrelRules.Take:1", RuleLog.StatusSeconds))
            {
                RuleLog.Every("RainBarrelRules.Take:1", RuleLog.StatusSeconds,
                    $"RainBarrelRules.Take: returns {RuleLog.Shown(takeResult)} because !IsUsable(current) || " +
                    $"requested < 1");
            }

            return takeResult;
        }

        int available = (int)current;
        if (available < 1)
        {
            var rejected = OperationResponse<int>.Rejected(Empty);
            if (RuleLog.Take("RainBarrelRules.Take:42", RuleLog.StatusSeconds))
            {
                RuleLog.Every("RainBarrelRules.Take:42", RuleLog.StatusSeconds,
                    $"RainBarrelRules.Take: returns {rejected} because available < 1 (line 42)");
            }

            return rejected;
        }

        var success = OperationResponse<int>.Success(Math.Min(requested, available), Taken);
        if (RuleLog.Take("RainBarrelRules.Take:43", RuleLog.StatusSeconds))
        {
            RuleLog.Every("RainBarrelRules.Take:43", RuleLog.StatusSeconds,
                $"RainBarrelRules.Take: returns {success} (line 43)");
        }

        return success;
    }

    private static bool IsUsable(float value)
    {
        if (RuleLog.Take("RainBarrelRules.IsUsable", RuleLog.StatusSeconds))
        {
            RuleLog.Every("RainBarrelRules.IsUsable", RuleLog.StatusSeconds,
                $"RainBarrelRules.IsUsable(value={RuleLog.Shown(value)})");
        }

        return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
    }
}
