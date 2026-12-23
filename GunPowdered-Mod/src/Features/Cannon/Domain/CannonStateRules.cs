// CannonStateRules.cs - What a Cannon Stock holds, as its network object stores it

using GunPowdered.Core;

namespace GunPowdered.Features.Cannon.Domain;

/// <summary>What a Cannon Stock holds, as its network object stores it.</summary>
internal readonly record struct CannonStatus
{
    internal CannonStatus(bool mounted, bool loaded, bool lit)
    {
        if (RuleLog.Due("CannonStatus.CannonStatus", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonStatus.CannonStatus", RuleLog.StatusSeconds,
                $"CannonStatus.CannonStatus(mounted={RuleLog.Shown(mounted)}, loaded={RuleLog.Shown(loaded)}, " +
                    $"lit={RuleLog.Shown(lit)})");
        }

        Mounted = mounted;
        Loaded = loaded;
        Lit = lit;
    }

    internal bool Mounted { get; }
    internal bool Loaded { get; }

    /// <summary>The fuse burns (the shot follows on its own).</summary>
    internal bool Lit { get; }
}

/// <summary>
///     Which action a player may take at a Cannon Stock (D-052 addendum, D-053), pure. Each check answers null when the
///     action is allowed, else the reason shown to the player. Order of play: mount the cannon, load it at the muzzle
///     (gunpowder + one Cannon Ball), aim from the stock, light the fuse with a torch in hand; the cannon can be taken
///     off again (its load comes back too).
/// </summary>
internal static class CannonStateRules
{
    internal const string NeedCannon = "You need a Hand Cannon to mount",
        AlreadyMounted = "A Hand Cannon is already mounted",
        NotMounted = "Mount a Hand Cannon first",
        AlreadyLoaded = "The Hand Cannon is already loaded",
        NotLoaded = "Load the Hand Cannon first",
        NeedBall = "You need an Iron Cannon Ball or a better one",
        NeedTorch = "Hold a torch to light the fuse",
        FuseBurning = "The fuse is already burning";

    /// <summary>Mounting needs an empty stock and a Hand Cannon in the inventory.</summary>
    internal static string WhyNotMount(CannonStatus s, bool haveCannon)
    {
        if (RuleLog.Due("CannonStateRules.WhyNotMount", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonStateRules.WhyNotMount", RuleLog.StatusSeconds,
                $"CannonStateRules.WhyNotMount(s={RuleLog.Shown(s)}, haveCannon={RuleLog.Shown(haveCannon)})");
        }

        if (s.Mounted)
        {
            if (RuleLog.Due("CannonStateRules.WhyNotMount:1", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CannonStateRules.WhyNotMount:1", RuleLog.StatusSeconds,
                    $"CannonStateRules.WhyNotMount: returns {RuleLog.Shown(AlreadyMounted)} because s.Mounted");
            }

            return AlreadyMounted;
        }

        string whyNotMount = haveCannon ? null : NeedCannon;
        if (RuleLog.Due("CannonStateRules.WhyNotMount:37", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonStateRules.WhyNotMount:37", RuleLog.StatusSeconds,
                $"CannonStateRules.WhyNotMount: returns {whyNotMount} (line 37)");
        }

        return whyNotMount;
    }

    /// <summary>Taking the cannon off needs a mounted cannon whose fuse is not burning.</summary>
    internal static string WhyNotUnmount(CannonStatus s)
    {
        if (RuleLog.Due("CannonStateRules.WhyNotUnmount", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonStateRules.WhyNotUnmount", RuleLog.StatusSeconds,
                $"CannonStateRules.WhyNotUnmount(s={RuleLog.Shown(s)})");
        }

        if (!s.Mounted)
        {
            if (RuleLog.Due("CannonStateRules.WhyNotUnmount:2", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CannonStateRules.WhyNotUnmount:2", RuleLog.StatusSeconds,
                    $"CannonStateRules.WhyNotUnmount: returns {RuleLog.Shown(NotMounted)} because !s.Mounted");
            }

            return NotMounted;
        }

        string whyNotUnmount = s.Lit ? FuseBurning : null;
        if (RuleLog.Due("CannonStateRules.WhyNotUnmount:45", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonStateRules.WhyNotUnmount:45", RuleLog.StatusSeconds,
                $"CannonStateRules.WhyNotUnmount: returns {whyNotUnmount} (line 45)");
        }

        return whyNotUnmount;
    }

    /// <summary>
    ///     Loading needs a mounted, empty cannon, powderNeed gunpowder and one ball. The gunpowder reason names how
    ///     much is needed.
    /// </summary>
    internal static string WhyNotLoad(CannonStatus s, int powderHave, int powderNeed, int ballsHave)
    {
        if (RuleLog.Due("CannonStateRules.WhyNotLoad", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonStateRules.WhyNotLoad", RuleLog.StatusSeconds,
                $"CannonStateRules.WhyNotLoad(s={RuleLog.Shown(s)}, powderHave={RuleLog.Shown(powderHave)}, " +
                    $"powderNeed={RuleLog.Shown(powderNeed)}, ballsHave={RuleLog.Shown(ballsHave)})");
        }

        if (!s.Mounted)
        {
            if (RuleLog.Due("CannonStateRules.WhyNotLoad:3", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CannonStateRules.WhyNotLoad:3", RuleLog.StatusSeconds,
                    $"CannonStateRules.WhyNotLoad: returns {RuleLog.Shown(NotMounted)} because !s.Mounted");
            }

            return NotMounted;
        }

        if (s.Loaded)
        {
            const string whyNotLoad = AlreadyLoaded;
            if (RuleLog.Due("CannonStateRules.WhyNotLoad:53", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CannonStateRules.WhyNotLoad:53", RuleLog.StatusSeconds,
                    $"CannonStateRules.WhyNotLoad: returns {whyNotLoad} because s.Loaded={s.Loaded} (line 53)");
            }

            return whyNotLoad;
        }

        if (powderHave < powderNeed)
        {
            string whyNotLoadResult = "You need " + powderNeed + " Gunpowder";
            if (RuleLog.Due("CannonStateRules.WhyNotLoad:54", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CannonStateRules.WhyNotLoad:54", RuleLog.StatusSeconds,
                    $"CannonStateRules.WhyNotLoad: returns {whyNotLoadResult} because powderHave < powderNeed (line " +
                        $"54)");
            }

            return whyNotLoadResult;
        }

        string whyNotLoadValue = ballsHave >= 1 ? null : NeedBall;
        if (RuleLog.Due("CannonStateRules.WhyNotLoad:55", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonStateRules.WhyNotLoad:55", RuleLog.StatusSeconds,
                $"CannonStateRules.WhyNotLoad: returns {whyNotLoadValue} (line 55)");
        }

        return whyNotLoadValue;
    }

    /// <summary>Aiming needs a loaded cannon.</summary>
    internal static string WhyNotAim(CannonStatus s)
    {
        if (RuleLog.Due("CannonStateRules.WhyNotAim", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonStateRules.WhyNotAim", RuleLog.StatusSeconds,
                $"CannonStateRules.WhyNotAim(s={RuleLog.Shown(s)})");
        }

        if (!s.Mounted)
        {
            if (RuleLog.Due("CannonStateRules.WhyNotAim:4", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CannonStateRules.WhyNotAim:4", RuleLog.StatusSeconds,
                    $"CannonStateRules.WhyNotAim: returns {RuleLog.Shown(NotMounted)} because !s.Mounted");
            }

            return NotMounted;
        }

        string whyNotAim = s.Loaded ? null : NotLoaded;
        if (RuleLog.Due("CannonStateRules.WhyNotAim:63", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonStateRules.WhyNotAim:63", RuleLog.StatusSeconds,
                $"CannonStateRules.WhyNotAim: returns {whyNotAim} (line 63)");
        }

        return whyNotAim;
    }

    /// <summary>Lighting the fuse needs a loaded cannon, no fuse burning yet and a torch in hand.</summary>
    internal static string WhyNotLight(CannonStatus s, bool torchInHand)
    {
        if (RuleLog.Due("CannonStateRules.WhyNotLight", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonStateRules.WhyNotLight", RuleLog.StatusSeconds,
                $"CannonStateRules.WhyNotLight(s={RuleLog.Shown(s)}, torchInHand={RuleLog.Shown(torchInHand)})");
        }

        string aim = WhyNotAim(s);
        if (aim != null)
        {
            string whyNotLight = aim;
            if (RuleLog.Due("CannonStateRules.WhyNotLight:71", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CannonStateRules.WhyNotLight:71", RuleLog.StatusSeconds,
                    $"CannonStateRules.WhyNotLight: returns {whyNotLight} because aim != null (line 71)");
            }

            return whyNotLight;
        }

        if (s.Lit)
        {
            const string whyNotLightResult = FuseBurning;
            if (RuleLog.Due("CannonStateRules.WhyNotLight:72", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CannonStateRules.WhyNotLight:72", RuleLog.StatusSeconds,
                    $"CannonStateRules.WhyNotLight: returns {whyNotLightResult} because s.Lit={s.Lit} (line 72)");
            }

            return whyNotLightResult;
        }

        string whyNotLightValue = torchInHand ? null : NeedTorch;
        if (RuleLog.Due("CannonStateRules.WhyNotLight:73", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CannonStateRules.WhyNotLight:73", RuleLog.StatusSeconds,
                $"CannonStateRules.WhyNotLight: returns {whyNotLightValue} (line 73)");
        }

        return whyNotLightValue;
    }
}
