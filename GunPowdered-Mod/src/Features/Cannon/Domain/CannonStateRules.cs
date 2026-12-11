using GunPowdered.Core;
namespace GunPowdered.Features.Cannon.Domain
{
    /// <summary>What a Cannon Stock holds, as its network object stores it.</summary>
    internal readonly struct CannonStatus
    {
        internal CannonStatus(bool mounted, bool loaded, bool lit)
        {
            if (RuleLog.Due("CannonStatus.CannonStatus", 2d)) RuleLog.Every("CannonStatus.CannonStatus", 2d, $"CannonStatus.CannonStatus(mounted={RuleLog.Shown(mounted)}, loaded={RuleLog.Shown(loaded)}, lit={RuleLog.Shown(lit)})");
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
    /// Which action a player may take at a Cannon Stock (D-052 addendum, D-053), pure. Each check answers null when the action is allowed, else
    /// the reason shown to the player. Order of play: mount the cannon, load it at the muzzle (gunpowder + one Cannon Ball), aim from the stock,
    /// light the fuse with a torch in hand; the cannon can be taken off again (its load comes back too).
    /// </summary>
    internal static class CannonStateRules
    {
        internal const string NeedCannon = "You need a Hand Cannon to mount", AlreadyMounted = "A Hand Cannon is already mounted",
            NotMounted = "Mount a Hand Cannon first", AlreadyLoaded = "The Hand Cannon is already loaded", NotLoaded = "Load the Hand Cannon first",
            NeedBall = "You need an Iron Cannon Ball or a better one", NeedTorch = "Hold a torch to light the fuse", FuseBurning = "The fuse is already burning";

        /// <summary>Mounting needs an empty stock and a Hand Cannon in the inventory.</summary>
        internal static string WhyNotMount(CannonStatus s, bool haveCannon)
        {
            if (RuleLog.Due("CannonStateRules.WhyNotMount", 2d)) RuleLog.Every("CannonStateRules.WhyNotMount", 2d, $"CannonStateRules.WhyNotMount(s={RuleLog.Shown(s)}, haveCannon={RuleLog.Shown(haveCannon)})");
            if (s.Mounted) return AlreadyMounted;
            { var whyNotMount = haveCannon ? null : NeedCannon; if (RuleLog.Due("CannonStateRules.WhyNotMount:37", 2d)) RuleLog.Every("CannonStateRules.WhyNotMount:37", 2d, $"CannonStateRules.WhyNotMount: returns {whyNotMount} (line 37)"); return whyNotMount; }
        }

        /// <summary>Taking the cannon off needs a mounted cannon whose fuse is not burning.</summary>
        internal static string WhyNotUnmount(CannonStatus s)
        {
            if (RuleLog.Due("CannonStateRules.WhyNotUnmount", 2d)) RuleLog.Every("CannonStateRules.WhyNotUnmount", 2d, $"CannonStateRules.WhyNotUnmount(s={RuleLog.Shown(s)})");
            if (!s.Mounted) return NotMounted;
            { var whyNotUnmount = s.Lit ? FuseBurning : null; if (RuleLog.Due("CannonStateRules.WhyNotUnmount:45", 2d)) RuleLog.Every("CannonStateRules.WhyNotUnmount:45", 2d, $"CannonStateRules.WhyNotUnmount: returns {whyNotUnmount} (line 45)"); return whyNotUnmount; }
        }

        /// <summary>Loading needs a mounted, empty cannon, powderNeed gunpowder and one ball. The gunpowder reason names how much is needed.</summary>
        internal static string WhyNotLoad(CannonStatus s, int powderHave, int powderNeed, int ballsHave)
        {
            if (RuleLog.Due("CannonStateRules.WhyNotLoad", 2d)) RuleLog.Every("CannonStateRules.WhyNotLoad", 2d, $"CannonStateRules.WhyNotLoad(s={RuleLog.Shown(s)}, powderHave={RuleLog.Shown(powderHave)}, powderNeed={RuleLog.Shown(powderNeed)}, ballsHave={RuleLog.Shown(ballsHave)})");
            if (!s.Mounted) return NotMounted;
            if (s.Loaded) { var whyNotLoad = AlreadyLoaded; if (RuleLog.Due("CannonStateRules.WhyNotLoad:53", 2d)) RuleLog.Every("CannonStateRules.WhyNotLoad:53", 2d, $"CannonStateRules.WhyNotLoad: returns {whyNotLoad} because s.Loaded (line 53)"); return whyNotLoad; }
            if (powderHave < powderNeed) { var whyNotLoadResult = "You need " + powderNeed + " Gunpowder"; if (RuleLog.Due("CannonStateRules.WhyNotLoad:54", 2d)) RuleLog.Every("CannonStateRules.WhyNotLoad:54", 2d, $"CannonStateRules.WhyNotLoad: returns {whyNotLoadResult} because powderHave < powderNeed (line 54)"); return whyNotLoadResult; }
            { var whyNotLoadValue = ballsHave >= 1 ? null : NeedBall; if (RuleLog.Due("CannonStateRules.WhyNotLoad:55", 2d)) RuleLog.Every("CannonStateRules.WhyNotLoad:55", 2d, $"CannonStateRules.WhyNotLoad: returns {whyNotLoadValue} (line 55)"); return whyNotLoadValue; }
        }

        /// <summary>Aiming needs a loaded cannon.</summary>
        internal static string WhyNotAim(CannonStatus s)
        {
            if (RuleLog.Due("CannonStateRules.WhyNotAim", 2d)) RuleLog.Every("CannonStateRules.WhyNotAim", 2d, $"CannonStateRules.WhyNotAim(s={RuleLog.Shown(s)})");
            if (!s.Mounted) return NotMounted;
            { var whyNotAim = s.Loaded ? null : NotLoaded; if (RuleLog.Due("CannonStateRules.WhyNotAim:63", 2d)) RuleLog.Every("CannonStateRules.WhyNotAim:63", 2d, $"CannonStateRules.WhyNotAim: returns {whyNotAim} (line 63)"); return whyNotAim; }
        }

        /// <summary>Lighting the fuse needs a loaded cannon, no fuse burning yet and a torch in hand.</summary>
        internal static string WhyNotLight(CannonStatus s, bool torchInHand)
        {
            if (RuleLog.Due("CannonStateRules.WhyNotLight", 2d)) RuleLog.Every("CannonStateRules.WhyNotLight", 2d, $"CannonStateRules.WhyNotLight(s={RuleLog.Shown(s)}, torchInHand={RuleLog.Shown(torchInHand)})");
            string aim = WhyNotAim(s);
            if (aim != null) { var whyNotLight = aim; if (RuleLog.Due("CannonStateRules.WhyNotLight:71", 2d)) RuleLog.Every("CannonStateRules.WhyNotLight:71", 2d, $"CannonStateRules.WhyNotLight: returns {whyNotLight} because aim != null (line 71)"); return whyNotLight; }
            if (s.Lit) { var whyNotLightResult = FuseBurning; if (RuleLog.Due("CannonStateRules.WhyNotLight:72", 2d)) RuleLog.Every("CannonStateRules.WhyNotLight:72", 2d, $"CannonStateRules.WhyNotLight: returns {whyNotLightResult} because s.Lit (line 72)"); return whyNotLightResult; }
            { var whyNotLightValue = torchInHand ? null : NeedTorch; if (RuleLog.Due("CannonStateRules.WhyNotLight:73", 2d)) RuleLog.Every("CannonStateRules.WhyNotLight:73", 2d, $"CannonStateRules.WhyNotLight: returns {whyNotLightValue} (line 73)"); return whyNotLightValue; }
        }
    }
}
