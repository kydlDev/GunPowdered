// ModSettings.MobileCannon.cs - The Mobile Cannon numbers (D-105: moving it by hand is slow and tiring) as dev-only ...

using KydlCore.Common;

namespace GunPowdered.Configuration;

/// <summary>
///     The Mobile Cannon numbers (D-105: moving it by hand is slow and tiring) as dev-only Tunables (KydlTools F7).
/// </summary>
internal static partial class ModSettings
{
    internal static readonly Tunable<float> MobileCannonPullSpeed =
        new("MobileCannon", "MobileCannonPullSpeed", 3.5f, 1f,
            10f,
            "Fastest a player walks while moving the Mobile Cannon by hand, in m/s (1-10; user: about 3-4).");

    internal static readonly Tunable<float> MobileCannonPullStamina = new("MobileCannon", "MobileCannonPullStamina", 6f,
        0f, 50f,
        "Stamina per second a player uses while moving the Mobile Cannon by hand (0-50); at no stamina the player " +
        "lets go.");

    internal static readonly Tunable<float> MobileCannonMinPitch =
        new("MobileCannon", "MobileCannonMinPitch", -5f, -20f,
            0f,
            "Lowest barrel elevation in degrees (-20-0).");

    internal static readonly Tunable<float> MobileCannonMaxPitch = new("MobileCannon", "MobileCannonMaxPitch", 25f, 5f,
        45f,
        "Highest barrel elevation in degrees (5-45).");

    internal static readonly Tunable<float> MobileCannonPitchStep = new("MobileCannon", "MobileCannonPitchStep", 1f,
        0.25f, 5f,
        "Degrees of elevation per mouse-wheel notch on the crank (0.25-5).");

    internal static readonly Tunable<float> MobileCannonMuzzleSpeed =
        new("MobileCannon", "MobileCannonMuzzleSpeed", 30f,
            10f, 80f,
            "Speed of the Mobile Cannon's ball at the muzzle in m/s (10-80; 30 = about 45 m at 15 degrees, 69 m at " +
                "25).");

    internal static readonly Tunable<int> MobileCannonPowderPerShot =
        new("MobileCannon", "MobileCannonPowderPerShot", 3,
            1, 20,
            "Gunpowder one Mobile Cannon shot uses (1-20); plus one Cannon Ball.");

    internal static readonly Tunable<float> MobileCannonLoadSeconds = new("MobileCannon", "MobileCannonLoadSeconds", 4f,
        0.5f, 20f,
        "Seconds the player loads at the muzzle (0.5-20).");

    internal static readonly Tunable<float> MobileCannonFuseSeconds =
        new("MobileCannon", "MobileCannonFuseSeconds", 1.5f,
            0.2f, 6f,
            "Seconds from the torch on the touch hole to the shot (0.2-6).");

    internal static readonly Tunable<float> MobileCannonRecoil = new("MobileCannon", "MobileCannonRecoil", 1.5f, 0f, 6f,
        "Speed in m/s the cannon rolls back when it fires (0-6).");

    internal static readonly Tunable<float> MobileCannonHitchRange =
        new("MobileCannon", "MobileCannonHitchRange", 6f, 1f,
            20f,
            "Farthest a harnessed Asksvin's tow hook may be from the cannon's tow ring to hitch it, in m (1-20; " +
                "D-116).");

    internal static readonly Tunable<float> MobileCannonTowExtraMass = new("MobileCannon", "MobileCannonTowExtraMass",
        200f, 0f, 1000f,
        "Mass added to a towing Asksvin while the cannon is hitched (0-1000; the game does the same for a player " +
        "pulling a cart). Without it the cannon holds the Asksvin back to about 5 of its 9 m/s (lab a8tow5); D-105 " +
        "wants its full speed.");

    // D-107 (user 2026-11-20): the Mobile Cannon's ball hits harder than the Hand Cannon's and should chip away at the
    // Ashlands fortresses (their walls, gates and pillars need tool tier 5, Ashlands_Fortress_* in the ripped prefabs).
    // D-145: pierce and the tool tier are now the ball's part (ModSettings.CannonBalls).
    internal static readonly Tunable<float> MobileCannonBlunt =
        new("MobileCannon", "MobileCannonBlunt", 120f, 0f, 2000f,
            "Blunt damage of the Mobile Cannon's ball (0-2000, D-107).");

    internal static readonly Tunable<float> MobileCannonPickaxe = new("MobileCannon", "MobileCannonPickaxe", 250f, 0f,
        2000f,
        "Pickaxe damage of the Mobile Cannon's ball against stone, rocks and walls (0-2000, D-108; was 120 in D-107).");

    internal static readonly Tunable<float> MobileCannonFire = new("MobileCannon", "MobileCannonFire", 10f, 0f, 100f,
        "Fire damage per second of the burning the Mobile Cannon's ball sets, for 5 s (0-100, D-107).");
}
