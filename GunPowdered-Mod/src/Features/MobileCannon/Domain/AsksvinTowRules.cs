// AsksvinTowRules.cs - The Asksvin harness and towing the Mobile Cannon (D-063, D-116): the harness goes on a ...

using System;
using GunPowdered.Core;

namespace GunPowdered.Features.MobileCannon.Domain;

/// <summary>
///     The Asksvin harness and towing the Mobile Cannon (D-063, D-116): the harness goes on a saddled tame Asksvin; E
///     on the cannon's tow ring hitches it to the nearest harnessed Asksvin; ridden or following (unridden), the
///     Asksvin tows it. Pure, so the unit tests link it in.
/// </summary>
public static class AsksvinTowRules
{
    internal const string NotTamed = "Tame the Asksvin first";
    internal const string NoSaddle = "Put a saddle on the Asksvin first";
    internal const string HasHarness = "This Asksvin already wears a harness";
    internal const string HeldByPlayer = "Let go of the cannon first";
    internal const string AlreadyTowed = "The cannon is already hitched";

    /// <summary>
    ///     Roll (about the cannon's length) a towed cannon may take before it is held: side slopes still tilt it, a
    ///     yank cannot tip it over (deg).
    /// </summary>
    internal const float MaxRoll = 25f;

    /// <summary>
    ///     Pitch (nose up or down) a towed cannon may take before it is held (deg): the trail end is on the hook, so
    ///     more than this is a somersault.
    /// </summary>
    internal const float MaxPitch = 40f;

    /// <summary>
    ///     Roll / pitch against world up a towed cannon may never pass (deg), however the ground under it slopes: past
    ///     these it would go over.
    /// </summary>
    internal const float MaxWorldRoll = 30f, MaxWorldPitch = 45f;

    /// <summary>
    ///     Highest spin (rad/s) a towed cannon may have: the game's default 7 let one joint yank roll it over between
    ///     two keeper steps.
    /// </summary>
    internal const float MaxTowSpin = 3.5f;

    /// <summary>
    ///     Highest speed (m/s) a towed cannon may move relative to its Asksvin. A wheel caught on a tree loads the
    ///     joint like a spring; when it came free the solver flung the cannon at 48-62 m/s next to a 9 m/s Asksvin and
    ///     it went over (a19full mobilecannon-tow-trees: flips 4). A cart cannot outrun what pulls it by more than a
    ///     swing in a turn (passing runs: up to about 7 m/s), so 10 m/s leaves the turns alone and stops the fling.
    /// </summary>
    internal const float MaxTowSlip = 10f;

    /// <summary>
    ///     Sideways reach (m from the cart's middle line) inside which an obstacle pushes the towed cart aside: half
    ///     the wheel track and a margin.
    /// </summary>
    internal const float DodgeClearance = 1.6f;

    /// <summary>
    ///     How far ahead of the cart's middle (m) an obstacle starts to push; beside the body (down to -DodgeBehind) it
    ///     pushes at full strength.
    /// </summary>
    internal const float DodgeAhead = 4.5f, DodgeBehind = 1.5f;

    /// <summary>Strongest sideways push (m/s^2) of one obstacle: right next to a wheel.</summary>
    internal const float DodgeStrength = 30f;

    /// <summary>
    ///     How far (m) the tow hook may move down or up from its place on level ground, to follow the ground under it
    ///     on a slope.
    /// </summary>
    internal const float MaxHookDrop = 3f;

    /// <summary>
    ///     How fast (m/s) the tow hook follows the ground under it: quick enough for a cliff face, slow enough that the
    ///     cannon is not yanked.
    /// </summary>
    internal const float HookDropSpeed = 4f;

    /// <summary>
    ///     Why the harness cannot go on this animal. Expected outcome: null when it can, else the message shown to the
    ///     player.
    /// </summary>
    public static string WhyNotHarness(bool tamed, bool saddled, bool harnessed)
    {
        if (RuleLog.Due("AsksvinTowRules.WhyNotHarness", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.WhyNotHarness", RuleLog.StatusSeconds,
                $"AsksvinTowRules.WhyNotHarness(tamed={RuleLog.Shown(tamed)}, saddled={RuleLog.Shown(saddled)}, " +
                    $"harnessed={RuleLog.Shown(harnessed)})");
        }

        if (!tamed)
        {
            if (RuleLog.Due("AsksvinTowRules.WhyNotHarness:1", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.WhyNotHarness:1", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.WhyNotHarness: returns {RuleLog.Shown(NotTamed)} because !tamed");
            }

            return NotTamed;
        }

        if (!saddled)
        {
            const string whyNotHarness = NoSaddle;
            if (RuleLog.Due("AsksvinTowRules.WhyNotHarness:21", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.WhyNotHarness:21", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.WhyNotHarness: returns {whyNotHarness} because saddled={saddled} (line 21)");
            }

            return whyNotHarness;
        }

        string whyNotHarnessResult = harnessed ? HasHarness : null;
        if (RuleLog.Due("AsksvinTowRules.WhyNotHarness:22", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.WhyNotHarness:22", RuleLog.StatusSeconds,
                $"AsksvinTowRules.WhyNotHarness: returns {whyNotHarnessResult} (line 22)");
        }

        return whyNotHarnessResult;
    }

    /// <summary>Why the cannon cannot be hitched. Expected outcome: null when it can, else the message shown to the
    /// player.</summary>
    public static string WhyNotHitch(bool towed, bool heldByPlayer, bool animalNear, float range)
    {
        if (RuleLog.Due("AsksvinTowRules.WhyNotHitch", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.WhyNotHitch", RuleLog.StatusSeconds,
                $"AsksvinTowRules.WhyNotHitch(towed={RuleLog.Shown(towed)}, " +
                    $"heldByPlayer={RuleLog.Shown(heldByPlayer)}, animalNear={RuleLog.Shown(animalNear)}, " +
                    $"range={RuleLog.Shown(range)})");
        }

        if (towed)
        {
            if (RuleLog.Due("AsksvinTowRules.WhyNotHitch:2", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.WhyNotHitch:2", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.WhyNotHitch: returns {RuleLog.Shown(AlreadyTowed)} because towed");
            }

            return AlreadyTowed;
        }

        if (heldByPlayer)
        {
            const string whyNotHitch = HeldByPlayer;
            if (RuleLog.Due("AsksvinTowRules.WhyNotHitch:30", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.WhyNotHitch:30", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.WhyNotHitch: returns {whyNotHitch} because heldByPlayer={heldByPlayer} (line " +
                        $"30)");
            }

            return whyNotHitch;
        }

        string whyNotHitchResult = animalNear ? null : NoAnimal(range);
        if (RuleLog.Due("AsksvinTowRules.WhyNotHitch:31", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.WhyNotHitch:31", RuleLog.StatusSeconds,
                $"AsksvinTowRules.WhyNotHitch: returns {whyNotHitchResult} (line 31)");
        }

        return whyNotHitchResult;
    }

    /// <summary>The message when no harnessed Asksvin is near the tow ring.</summary>
    public static string NoAnimal(float range)
    {
        string noAnimalResult = "No harnessed Asksvin within " + range.ToString("0") + " m of the tow ring";
        if (RuleLog.Due("AsksvinTowRules.NoAnimal:3", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.NoAnimal:3", RuleLog.StatusSeconds,
                $"AsksvinTowRules.NoAnimal: returns {RuleLog.Shown(noAnimalResult)}");
        }

        return noAnimalResult;
    }

    /// <summary>
    ///     Whether a hitched cannon stays hitched. Expected outcome: false once the animal is gone, dead or lost its
    ///     harness.
    /// </summary>
    public static bool KeepsTowing(bool animalExists, bool animalDead, bool harnessed)
    {
        bool keepsTowingResult = animalExists && !animalDead && harnessed;
        if (RuleLog.Due("AsksvinTowRules.KeepsTowing:5", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.KeepsTowing:5", RuleLog.StatusSeconds,
                $"AsksvinTowRules.KeepsTowing: returns {RuleLog.Shown(keepsTowingResult)}");
        }

        return keepsTowingResult;
    }

    /// <summary>
    ///     The nearer of two candidates (distance in m; a negative distance means "none yet"). Expected outcome: true
    ///     when the new one wins.
    /// </summary>
    public static bool Nearer(float candidate, float best, float range)
    {
        bool nearerResult = candidate <= range && (best < 0f || candidate < best);
        if (RuleLog.Due("AsksvinTowRules.Nearer:7", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.Nearer:7", RuleLog.StatusSeconds,
                $"AsksvinTowRules.Nearer: returns {RuleLog.Shown(nearerResult)}");
        }

        return nearerResult;
    }

    /// <summary>
    ///     How much of a harness vertex rides the saddle's spine bone (the rest stays on the animal's root), by its
    ///     position along the animal (z, m; forward is +). Expected outcome: 1 at or in front of
    ///     <paramref name="front" /> (the trace anchors), 0 at or behind <paramref name="rear" /> (the spreader),
    ///     linear between.
    /// </summary>
    public static float SaddleWeight(float z, float front, float rear)
    {
        if (RuleLog.Due("AsksvinTowRules.SaddleWeight", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.SaddleWeight", RuleLog.StatusSeconds,
                $"AsksvinTowRules.SaddleWeight(z={RuleLog.Shown(z)}, front={RuleLog.Shown(front)}, " +
                    $"rear={RuleLog.Shown(rear)})");
        }

        if (front <= rear)
        {
            float saddleWeightResult = z >= front ? 1f : 0f;
            if (RuleLog.Due("AsksvinTowRules.SaddleWeight:9", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.SaddleWeight:9", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.SaddleWeight: returns {RuleLog.Shown(saddleWeightResult)} because front <= rear");
            }

            return saddleWeightResult;
        }

        float t = (z - rear) / (front - rear);
        float saddleWeight;
        if (t <= 0f)
        {
            saddleWeight = 0f;
        }
        else if (t >= 1f)
        {
            saddleWeight = 1f;
        }
        else
        {
            saddleWeight = t;
        }

        if (RuleLog.Due("AsksvinTowRules.SaddleWeight:52", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.SaddleWeight:52", RuleLog.StatusSeconds,
                $"AsksvinTowRules.SaddleWeight: returns {saddleWeight} (line 52)");
        }

        return saddleWeight;
    }

    /// <summary>
    ///     The angular acceleration (rad/s^2, about the tilt axis) that pulls a towed cannon back towards the ground's
    ///     tilt: a spring on the angle (deg) and a damper on its rate (rad/s). Expected outcome: 0 when level and
    ///     still; against the tilt and against the rate otherwise.
    /// </summary>
    public static float UprightAccel(float angleDeg, float rateRad)
    {
        float uprightAccelResult = -angleDeg * 0.0174533f * 60f - rateRad * 14f;
        if (RuleLog.Due("AsksvinTowRules.UprightAccel:11", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.UprightAccel:11", RuleLog.StatusSeconds,
                $"AsksvinTowRules.UprightAccel: returns {RuleLog.Shown(uprightAccelResult)}");
        }

        return uprightAccelResult;
    }

    /// <summary>
    ///     By how much the cannon's speed relative to the Asksvin is scaled. Expected outcome: 1 up to
    ///     <paramref name="limit" />, else limit / relative speed, so the scaled relative speed is exactly the limit.
    /// </summary>
    public static float SlipScale(float relativeSpeed, float limit)
    {
        if (RuleLog.Due("AsksvinTowRules.SlipScale", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.SlipScale", RuleLog.StatusSeconds,
                $"AsksvinTowRules.SlipScale(relativeSpeed={RuleLog.Shown(relativeSpeed)}, " +
                    $"limit={RuleLog.Shown(limit)})");
        }

        if (relativeSpeed <= limit || relativeSpeed <= 0f)
        {
            if (RuleLog.Due("AsksvinTowRules.SlipScale:within", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.SlipScale:within", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.SlipScale: returns 1f because relativeSpeed <= limit || relativeSpeed <= 0f - " +
                        $"relativeSpeed={RuleLog.Shown(relativeSpeed)}, limit={RuleLog.Shown(limit)}");
            }

            return 1f;
        }

        float scale = limit / relativeSpeed;
        if (RuleLog.Due("AsksvinTowRules.SlipScale:over", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.SlipScale:over", RuleLog.StatusSeconds,
                $"AsksvinTowRules.SlipScale: returns {scale} (over the limit)");
        }

        return scale;
    }

    /// <summary>
    ///     User 2026-11-24 (a19full tow-trees: the cart caught on trees the Asksvin had walked past): the sideways
    ///     acceleration (m/s^2, + = to the cart's right) one obstacle gives the towed cart, like a soft invisible field
    ///     round the obstacle. <paramref name="side" /> is the obstacle's sideways offset from the cart's middle line
    ///     (m, + = right), <paramref name="ahead" /> its distance ahead of the cart's middle (m, - = behind). Expected
    ///     outcome: 0 outside the field; otherwise away from the obstacle, stronger the nearer it is to the middle line
    ///     and the closer ahead; an obstacle dead ahead pushes to the right.
    /// </summary>
    public static float SidePush(float side, float ahead)
    {
        if (RuleLog.Due("AsksvinTowRules.SidePush", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.SidePush", RuleLog.StatusSeconds,
                $"AsksvinTowRules.SidePush(side={RuleLog.Shown(side)}, ahead={RuleLog.Shown(ahead)})");
        }

        float across = Math.Abs(side);
        if (across >= DodgeClearance || ahead > DodgeAhead || ahead < -DodgeBehind)
        {
            if (RuleLog.Due("AsksvinTowRules.SidePush:outside", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.SidePush:outside", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.SidePush: returns 0 because the obstacle is outside the field - " +
                        $"across={across}, ahead={ahead}");
            }

            return 0f;
        }

        float near = 1f - across / DodgeClearance;
        float soon = ahead <= 0f ? 1f : 1f - ahead / DodgeAhead;
        float away = side > 0f ? -1f : 1f;
        float push = away * DodgeStrength * near * soon;
        if (RuleLog.Due("AsksvinTowRules.SidePush:inside", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.SidePush:inside", RuleLog.StatusSeconds,
                $"AsksvinTowRules.SidePush: returns {push} (inside the field)");
        }

        return push;
    }

    /// <summary>
    ///     Of two signed excesses, the larger one (it needs the bigger correction). Expected outcome: 0 only when both
    ///     are 0.
    /// </summary>
    public static float Tighter(float a, float b)
    {
        float tighterResult = Math.Abs(a) >= Math.Abs(b) ? a : b;
        if (RuleLog.Due("AsksvinTowRules.Tighter:13", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.Tighter:13", RuleLog.StatusSeconds,
                $"AsksvinTowRules.Tighter: returns {RuleLog.Shown(tighterResult)}");
        }

        return tighterResult;
    }

    /// <summary>
    ///     How far (deg) a tilt is past its limit. Expected outcome: 0 inside +-limit, else the signed excess the
    ///     cannon is turned back by.
    /// </summary>
    public static float Excess(float angleDeg, float limit)
    {
        if (RuleLog.Due("AsksvinTowRules.Excess", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.Excess", RuleLog.StatusSeconds,
                $"AsksvinTowRules.Excess(angleDeg={RuleLog.Shown(angleDeg)}, limit={RuleLog.Shown(limit)})");
        }

        if (angleDeg > limit)
        {
            float excessResult2 = angleDeg - limit;
            if (RuleLog.Due("AsksvinTowRules.Excess:15", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.Excess:15", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.Excess: returns {RuleLog.Shown(excessResult2)} because angleDeg > limit");
            }

            return excessResult2;
        }

        if (angleDeg < -limit)
        {
            float excessResult = angleDeg + limit;
            if (RuleLog.Due("AsksvinTowRules.Excess:81", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.Excess:81", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.Excess: returns {excessResult} because angleDeg < -limit (line 81)");
            }

            return excessResult;
        }

        if (RuleLog.Due("AsksvinTowRules.Excess:82", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.Excess:82", RuleLog.StatusSeconds,
                $"AsksvinTowRules.Excess: returns 0f (line 82) - angleDeg={RuleLog.Shown(angleDeg)}, " +
                    $"limit={RuleLog.Shown(limit)}");
        }

        return 0f;
    }

    /// <summary>
    ///     D-143: the Asksvin's body stays level on a slope, so a hook fixed behind it hangs high above the ground
    ///     going uphill (2 m on the template's 39 degree cliff) and lifts the cannon's trail tip far above the harness
    ///     traces. The hook is lowered by how much lower the ground under it is than the ground under the animal
    ///     (raised when it is higher), clamped to <see cref="MaxHookDrop" />, moving at most
    ///     <paramref name="maxStep" /> m from <paramref name="current" /> per call. Expected outcome: 0 on level
    ///     ground; positive (down) going uphill; negative (up) going downhill.
    /// </summary>
    public static float HookDrop(float groundUnderAnimal, float groundUnderHook, float current, float maxStep)
    {
        if (RuleLog.Due("AsksvinTowRules.HookDrop", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.HookDrop", RuleLog.StatusSeconds,
                $"AsksvinTowRules.HookDrop(groundUnderAnimal={RuleLog.Shown(groundUnderAnimal)}, " +
                    $"groundUnderHook={RuleLog.Shown(groundUnderHook)}, current={RuleLog.Shown(current)}, " +
                    $"maxStep={RuleLog.Shown(maxStep)})");
        }

        float target = Math.Max(-MaxHookDrop, Math.Min(MaxHookDrop, groundUnderAnimal - groundUnderHook));
        float step = Math.Abs(maxStep);
        float drop;
        if (target > current + step)
        {
            drop = current + step;
        }
        else if (target < current - step)
        {
            drop = current - step;
        }
        else
        {
            drop = target;
        }

        if (RuleLog.Due("AsksvinTowRules.HookDrop:end", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.HookDrop:end", RuleLog.StatusSeconds,
                $"AsksvinTowRules.HookDrop: returns {RuleLog.Shown(drop)}");
        }

        return drop;
    }

    /// <summary>
    ///     The client that owns the towing animal simulates the cannon too. Expected outcome: "push" when this client
    ///     owns the cannon but another client owns the animal (hand the cannon over), "pull" when this client owns the
    ///     animal but not the cannon (take it, also when the old owner never hands it back), null when nothing changes.
    /// </summary>
    public static string OwnerMove(long me, long cannonOwner, long animalOwner)
    {
        if (RuleLog.Due("AsksvinTowRules.OwnerMove", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.OwnerMove", RuleLog.StatusSeconds,
                $"AsksvinTowRules.OwnerMove(me={RuleLog.Shown(me)}, cannonOwner={RuleLog.Shown(cannonOwner)}, " +
                    $"animalOwner={RuleLog.Shown(animalOwner)})");
        }

        if (animalOwner == 0L)
        {
            if (RuleLog.Due("AsksvinTowRules.OwnerMove:17", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.OwnerMove:17", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.OwnerMove: returns null because animalOwner == 0L - me={RuleLog.Shown(me)}, " +
                        $"cannonOwner={RuleLog.Shown(cannonOwner)}, animalOwner={RuleLog.Shown(animalOwner)}");
            }

            return null;
        }

        if (cannonOwner == me && animalOwner != me)
        {
            if (RuleLog.Due("AsksvinTowRules.OwnerMove:116", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.OwnerMove:116", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.OwnerMove: returns push - me={me}, cannonOwner={cannonOwner}, " +
                        $"animalOwner={animalOwner} (line 116)");
            }

            return "push";
        }

        if (cannonOwner != me && animalOwner == me)
        {
            if (RuleLog.Due("AsksvinTowRules.OwnerMove:117", RuleLog.StatusSeconds))
            {
                RuleLog.Every("AsksvinTowRules.OwnerMove:117", RuleLog.StatusSeconds,
                    $"AsksvinTowRules.OwnerMove: returns pull - me={me}, cannonOwner={cannonOwner}, " +
                        $"animalOwner={animalOwner} (line 117)");
            }

            return "pull";
        }

        if (RuleLog.Due("AsksvinTowRules.OwnerMove:118", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AsksvinTowRules.OwnerMove:118", RuleLog.StatusSeconds,
                $"AsksvinTowRules.OwnerMove: returns null (line 118) - me={RuleLog.Shown(me)}, " +
                    $"cannonOwner={RuleLog.Shown(cannonOwner)}, animalOwner={RuleLog.Shown(animalOwner)}");
        }

        return null;
    }
}
