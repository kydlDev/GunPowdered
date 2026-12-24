// DepositRefill.cs - When a gathered-out deposit (Bat Guano or Sulfurous Mud) holds its gatherables again: ...

using System;

namespace GunPowdered.Core;

/// <summary>
///     When a gathered-out deposit (Bat Guano or Sulfurous Mud) holds its gatherables again: 2 in-game days after it
///     was emptied (D-154, was 3 in D-019). Pure: times are seconds of world time, the day length comes from the
///     caller.
/// </summary>
internal static class DepositRefill
{
    internal const double DefaultDays = 2d;
    internal const double DefaultDayLengthSeconds = 1800d;

    /// <summary>
    ///     Expected outcome: world time (seconds) at which the deposit is full again; NaN when the input is bad.
    /// </summary>
    internal static double RefillAt(double emptiedAt, double days, double dayLengthSeconds)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"DepositRefill.RefillAt(emptiedAt={RuleLog.Shown(emptiedAt)}, days={RuleLog.Shown(days)}, " +
                $"dayLengthSeconds={RuleLog.Shown(dayLengthSeconds)})");
        }

        bool noTime = double.IsNaN(emptiedAt) || double.IsInfinity(emptiedAt);
        bool noLength = !(days >= 0) || !(dayLengthSeconds > 0); // also true for NaN
        bool bad = noTime || noLength;
        double refillAt = bad ? double.NaN : emptiedAt + days * dayLengthSeconds;
        if (RuleLog.Take("DepositRefill.RefillAt:19", RuleLog.StatusSeconds))
        {
            RuleLog.Every("DepositRefill.RefillAt:19", RuleLog.StatusSeconds,
                $"DepositRefill.RefillAt: returns {refillAt} (line 19)");
        }

        return refillAt;
    }

    /// <summary>Expected outcome: true when the refill time has been reached (bad input is never ready).</summary>
    internal static bool IsFull(double emptiedAt, double now, double days, double dayLengthSeconds)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"DepositRefill.IsFull(emptiedAt={RuleLog.Shown(emptiedAt)}, now={RuleLog.Shown(now)}, " +
                $"days={RuleLog.Shown(days)}, dayLengthSeconds={RuleLog.Shown(dayLengthSeconds)})");
        }

        double at = RefillAt(emptiedAt, days, dayLengthSeconds);
        bool isFull = !double.IsNaN(at) && !double.IsNaN(now) && now >= at;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"DepositRefill.IsFull: returns {isFull} (line 27)");
        }

        return isFull;
    }

    /// <summary>
    ///     Expected outcome: what a pick gives - the full amount from a full deposit, nothing from one that is not full
    ///     (D-056 d: a deposit is hidden and gives nothing until its refill time).
    /// </summary>
    internal static int Gives(bool full, int amount)
    {
        int givesResult = full && amount > 0 ? amount : 0;
        if (RuleLog.Take("DepositRefill.Gives:1", RuleLog.StatusSeconds))
        {
            RuleLog.Every("DepositRefill.Gives:1", RuleLog.StatusSeconds,
                $"DepositRefill.Gives: returns {RuleLog.Shown(givesResult)}");
        }

        return givesResult;
    }

    /// <summary>Expected outcome: true when the deposit's model is shown (only while it is full).</summary>
    internal static bool ShowsModel(bool full)
    {
        if (RuleLog.Take("DepositRefill.ShowsModel:3", RuleLog.StatusSeconds))
        {
            RuleLog.Every("DepositRefill.ShowsModel:3", RuleLog.StatusSeconds,
                $"DepositRefill.ShowsModel: returns {RuleLog.Shown(full)}");
        }

        return full;
    }

    /// <summary>Expected outcome: seconds until the refill, 0 when already full or the input is bad.</summary>
    internal static double SecondsLeft(double emptiedAt, double now, double days, double dayLengthSeconds)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"DepositRefill.SecondsLeft(emptiedAt={RuleLog.Shown(emptiedAt)}, now={RuleLog.Shown(now)}, " +
                $"days={RuleLog.Shown(days)}, dayLengthSeconds={RuleLog.Shown(dayLengthSeconds)})");
        }

        double at = RefillAt(emptiedAt, days, dayLengthSeconds);
        double secondsLeft = double.IsNaN(at) || double.IsNaN(now) ? 0d : Math.Max(0d, at - now);
        if (RuleLog.Take("DepositRefill.SecondsLeft:41", RuleLog.StatusSeconds))
        {
            RuleLog.Every("DepositRefill.SecondsLeft:41", RuleLog.StatusSeconds,
                $"DepositRefill.SecondsLeft: returns {secondsLeft} (line 41)");
        }

        return secondsLeft;
    }
}
