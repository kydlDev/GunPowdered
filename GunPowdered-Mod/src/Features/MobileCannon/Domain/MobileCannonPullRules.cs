// MobileCannonPullRules.cs - Moving the Mobile Cannon by hand (D-105, user 2026-11-19): slow and tiring, so a ...

using System;
using GunPowdered.Core;

namespace GunPowdered.Features.MobileCannon.Domain;

/// <summary>
///     Moving the Mobile Cannon by hand (D-105, user 2026-11-19): slow and tiring, so a harnessed Asksvin is the way to
///     move it far. Pure, so the unit tests check it: the player's speed is capped while hitched, moving costs stamina
///     per second, and at no stamina the player lets go.
/// </summary>
internal static class MobileCannonPullRules
{
    /// <summary>Below this speed (m/s) the player counts as standing: no stamina is used.</summary>
    internal const float StandingSpeed = 0.3f;

    /// <summary>
    ///     The walking speed while hitched: the game's speed, but never above <paramref name="maxSpeed" /> (and never
    ///     below 0).
    /// </summary>
    internal static float CapSpeed(float speed, float maxSpeed)
    {
        if (RuleLog.Due("MobileCannonPullRules.CapSpeed", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonPullRules.CapSpeed", RuleLog.StatusSeconds,
                $"MobileCannonPullRules.CapSpeed(speed={RuleLog.Shown(speed)}, maxSpeed={RuleLog.Shown(maxSpeed)})");
        }

        // speed clamped into 0 .. max(maxSpeed, 0): the Min / Max form has no ties where a mutant gives the same number
        // (a11gate Stryker: 3 such survivors)
        float max = Math.Max(maxSpeed, 0f);
        float min = Math.Min(Math.Max(speed, 0f), max);
        if (RuleLog.Due("MobileCannonPullRules.CapSpeed:19", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonPullRules.CapSpeed:19", RuleLog.StatusSeconds,
                $"MobileCannonPullRules.CapSpeed: returns {min} (line 19)");
        }

        return min;
    }

    /// <summary>
    ///     Stamina used in one frame: <paramref name="perSecond" /> x the frame time while moving faster than
    ///     <see cref="StandingSpeed" />, else 0.
    /// </summary>
    internal static float StaminaCost(float speed, float deltaSeconds, float perSecond)
    {
        if (RuleLog.Due("MobileCannonPullRules.StaminaCost", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonPullRules.StaminaCost", RuleLog.StatusSeconds,
                $"MobileCannonPullRules.StaminaCost(speed={RuleLog.Shown(speed)}, " +
                    $"deltaSeconds={RuleLog.Shown(deltaSeconds)}, perSecond={RuleLog.Shown(perSecond)})");
        }

        if (speed <= StandingSpeed || deltaSeconds <= 0f || perSecond <= 0f)
        {
            if (RuleLog.Due("MobileCannonPullRules.StaminaCost:1", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MobileCannonPullRules.StaminaCost:1", RuleLog.StatusSeconds,
                    $"MobileCannonPullRules.StaminaCost: returns 0f because speed <= StandingSpeed || deltaSeconds " +
                        $"<= 0f || perSecond <= 0f - speed={RuleLog.Shown(speed)}, " +
                        $"deltaSeconds={RuleLog.Shown(deltaSeconds)}, perSecond={RuleLog.Shown(perSecond)}");
            }

            return 0f;
        }

        float staminaCost = perSecond * deltaSeconds;
        if (RuleLog.Due("MobileCannonPullRules.StaminaCost:27", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonPullRules.StaminaCost:27", RuleLog.StatusSeconds,
                $"MobileCannonPullRules.StaminaCost: returns {staminaCost} (line 27)");
        }

        return staminaCost;
    }

    /// <summary>True when the player has no stamina left and lets go of the cannon.</summary>
    internal static bool LetsGo(float stamina)
    {
        bool letsGoResult = stamina <= 0.01f;
        if (RuleLog.Due("MobileCannonPullRules.LetsGo:2", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonPullRules.LetsGo:2", RuleLog.StatusSeconds,
                $"MobileCannonPullRules.LetsGo: returns {RuleLog.Shown(letsGoResult)}");
        }

        return letsGoResult;
    }
}
