// MobileCannonFireRules.cs - Loading and firing the Mobile Cannon (D-045: one shot loaded at a time, kept over ...

using System;
using GunPowdered.Core;

namespace GunPowdered.Features.MobileCannon.Domain;

/// <summary>
///     Loading and firing the Mobile Cannon (D-045: one shot loaded at a time, kept over relogs; D-104: a torch on the
///     touch hole lights a short fuse). Pure, so the unit tests check it: each check answers null when allowed, else
///     the reason shown to the player; the range follows the elevation.
/// </summary>
internal static class MobileCannonFireRules
{
    internal const string AlreadyLoaded = "The Mobile Cannon is already loaded",
        NotLoaded = "Load the Mobile Cannon first (gunpowder and a Flametal Cannon Ball at the muzzle)",
        NeedBall = "You need a Flametal Cannon Ball or a better one",
        NeedTorch = "Hold a torch to light the fuse",
        FuseBurning = "The fuse is already burning";

    /// <summary>Loading needs an empty cannon, <paramref name="powderNeed" /> gunpowder and one Cannon Ball.</summary>
    internal static string WhyNotLoad(bool loaded, int powderHave, int powderNeed, int ballsHave)
    {
        if (RuleLog.Due("MobileCannonFireRules.WhyNotLoad", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonFireRules.WhyNotLoad", RuleLog.StatusSeconds,
                $"MobileCannonFireRules.WhyNotLoad(loaded={RuleLog.Shown(loaded)}, " +
                    $"powderHave={RuleLog.Shown(powderHave)}, powderNeed={RuleLog.Shown(powderNeed)}, " +
                    $"ballsHave={RuleLog.Shown(ballsHave)})");
        }

        if (loaded)
        {
            if (RuleLog.Due("MobileCannonFireRules.WhyNotLoad:1", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MobileCannonFireRules.WhyNotLoad:1", RuleLog.StatusSeconds,
                    $"MobileCannonFireRules.WhyNotLoad: returns {RuleLog.Shown(AlreadyLoaded)} because loaded");
            }

            return AlreadyLoaded;
        }

        if (powderHave < powderNeed)
        {
            string whyNotLoad = "You need " + powderNeed + " Gunpowder";
            if (RuleLog.Due("MobileCannonFireRules.WhyNotLoad:20", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MobileCannonFireRules.WhyNotLoad:20", RuleLog.StatusSeconds,
                    $"MobileCannonFireRules.WhyNotLoad: returns {whyNotLoad} because powderHave < powderNeed (line " +
                        $"20)");
            }

            return whyNotLoad;
        }

        string whyNotLoadResult = ballsHave >= 1 ? null : NeedBall;
        if (RuleLog.Due("MobileCannonFireRules.WhyNotLoad:21", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonFireRules.WhyNotLoad:21", RuleLog.StatusSeconds,
                $"MobileCannonFireRules.WhyNotLoad: returns {whyNotLoadResult} (line 21)");
        }

        return whyNotLoadResult;
    }

    /// <summary>Lighting needs a loaded cannon, no fuse burning yet and a torch in hand.</summary>
    internal static string WhyNotLight(bool loaded, bool lit, bool torchInHand)
    {
        if (RuleLog.Due("MobileCannonFireRules.WhyNotLight", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonFireRules.WhyNotLight", RuleLog.StatusSeconds,
                $"MobileCannonFireRules.WhyNotLight(loaded={RuleLog.Shown(loaded)}, lit={RuleLog.Shown(lit)}, " +
                    $"torchInHand={RuleLog.Shown(torchInHand)})");
        }

        if (!loaded)
        {
            if (RuleLog.Due("MobileCannonFireRules.WhyNotLight:2", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MobileCannonFireRules.WhyNotLight:2", RuleLog.StatusSeconds,
                    $"MobileCannonFireRules.WhyNotLight: returns {RuleLog.Shown(NotLoaded)} because !loaded");
            }

            return NotLoaded;
        }

        if (lit)
        {
            const string whyNotLight = FuseBurning;
            if (RuleLog.Due("MobileCannonFireRules.WhyNotLight:29", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MobileCannonFireRules.WhyNotLight:29", RuleLog.StatusSeconds,
                    $"MobileCannonFireRules.WhyNotLight: returns {whyNotLight} because lit={lit} (line 29)");
            }

            return whyNotLight;
        }

        string whyNotLightResult = torchInHand ? null : NeedTorch;
        if (RuleLog.Due("MobileCannonFireRules.WhyNotLight:30", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonFireRules.WhyNotLight:30", RuleLog.StatusSeconds,
                $"MobileCannonFireRules.WhyNotLight: returns {whyNotLightResult} (line 30)");
        }

        return whyNotLightResult;
    }

    /// <summary>
    ///     The flat distance a ball flies on level ground: speed^2 x sin(2 x pitch) / gravity (m); 0 for a level or
    ///     lower barrel or no gravity.
    /// </summary>
    internal static float Range(float speed, float pitchDegrees, float gravity)
    {
        if (RuleLog.Due("MobileCannonFireRules.Range", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonFireRules.Range", RuleLog.StatusSeconds,
                $"MobileCannonFireRules.Range(speed={RuleLog.Shown(speed)}, " +
                    $"pitchDegrees={RuleLog.Shown(pitchDegrees)}, gravity={RuleLog.Shown(gravity)})");
        }

        if (gravity <= 0f || speed <= 0f)
        {
            if (RuleLog.Due("MobileCannonFireRules.Range:3", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MobileCannonFireRules.Range:3", RuleLog.StatusSeconds,
                    $"MobileCannonFireRules.Range: returns 0f because gravity <= 0f || speed <= 0f - " +
                        $"speed={RuleLog.Shown(speed)}, pitchDegrees={RuleLog.Shown(pitchDegrees)}, " +
                        $"gravity={RuleLog.Shown(gravity)}");
            }

            return 0f;
        }

        double r = speed * speed * Math.Sin(2.0 * pitchDegrees * Math.PI / 180.0) / gravity;
        float rangeResult = r > 0 ? (float)r : 0f;
        if (RuleLog.Due("MobileCannonFireRules.Range:39", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonFireRules.Range:39", RuleLog.StatusSeconds,
                $"MobileCannonFireRules.Range: returns {rangeResult} (line 39)");
        }

        return rangeResult;
    }
}
