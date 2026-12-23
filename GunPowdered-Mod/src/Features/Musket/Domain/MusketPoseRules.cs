// MusketPoseRules.cs - The musket animations as numbers (D-092, user 2026-11-19: own hold, run, shoot and ...

using System;
using GunPowdered.Core;

namespace GunPowdered.Features.Musket.Domain;

/// <summary>
///     The musket animations as numbers (D-092, user 2026-11-19: own hold, run, shoot and reload animations). The game
///     animates the player; the mod then writes the arm and finger muscles of one frame, blended from the authored
///     <see cref="MusketPoses" />: the shouldered hold, the carry across the chest while running, a short recoil after
///     a shot, and the reload (musket muzzle up, one ramrod stroke per cartridge). Pure, so the unit tests check it.
/// </summary>
internal static class MusketPoseRules
{
    /// <summary>How long the recoil of one shot lasts.</summary>
    internal const float FireSeconds = 0.35f;

    /// <summary>The shooter has not shared any action yet (the action counter is not in the player's ZDO).</summary>
    internal const int NoActionYet = -1;

    /// <summary>One cartridge per 1.2 s (user 2026-11-19); one ramrod stroke each.</summary>
    internal const float ReloadSecondsPerCartridge = 1.2f;

    /// <summary>How long the arms take to go into the reload pose or into the carry.</summary>
    internal const float BlendSeconds = 0.25f;

    /// <summary>Running faster than this (m/s) carries the musket across the chest.</summary>
    internal const float CarrySpeed = 5f;

    /// <summary>
    ///     D-155: running must last this long before the musket goes to the side, so a short speed spike (a teleport, a
    ///     knock back) does not lower it.
    /// </summary>
    internal const float LowerAfterSeconds = 0.2f;

    /// <summary>
    ///     D-155: how long the aim click takes to bring the musket from the side up to the shoulder (the raise
    ///     animation).
    /// </summary>
    internal const float RaiseSeconds = 0.4f;

    /// <summary>D-155: the musket counts as up and ready to fire once the carry is this low.</summary>
    internal const float ReadyCarry = 0.02f;

    /// <summary>
    ///     D-098: another player's rig follows the action counter the shooter's client writes into the player's ZDO.
    ///     Decides whether the counter <paramref name="seq" /> (<see cref="NoActionYet" /> when absent) starts a new
    ///     action, given the counter this rig saw last (<paramref name="seen" />, -1 = this rig has not looked yet).
    ///     The first look at a shooter WITH a history only records it (an old shot is not replayed to someone who comes
    ///     near later); a first look at a shooter WITHOUT one records 0, so the shooter's very first action still plays
    ///     (it was swallowed before: lab a17bjornita3, DrakesTestLab Bjornita never showed the first shot). Expected
    ///     outcome: true when the action must start; <paramref name="newSeen" /> is what the rig remembers.
    /// </summary>
    internal static bool IsNewAction(int seq, int seen, out int newSeen)
    {
        if (RuleLog.Due("MusketPoseRules.IsNewAction", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.IsNewAction", RuleLog.StatusSeconds,
                $"MusketPoseRules.IsNewAction(seq={seq}, seen={seen})");
        }

        if (seq < 0)
        {
            newSeen = seen < 0 ? 0 : seen;
            if (RuleLog.Due("MusketPoseRules.IsNewAction:none", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MusketPoseRules.IsNewAction:none", RuleLog.StatusSeconds,
                    $"MusketPoseRules.IsNewAction: no action shared yet - returns false - seq={RuleLog.Shown(seq)}, " +
                        $"seen={RuleLog.Shown(seen)}");
            }

            return false;
        }

        newSeen = seq;
        bool start = seen >= 0 && seq != seen;
        if (RuleLog.Due("MusketPoseRules.IsNewAction:result", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.IsNewAction:result", RuleLog.StatusSeconds,
                "MusketPoseRules.IsNewAction: returns " + start);
        }

        return start;
    }

    /// <summary>
    ///     Writes the arm and finger muscles of one frame into <paramref name="into" />
    ///     (<see cref="MusketPoses.Count" /> values). <paramref name="seconds" /> is the time since the action began
    ///     (ignored for Hold); <paramref name="carry" /> is how far the player is in the running carry (0 .. 1).
    ///     Expected outcome: true when every value was written (false for a too short array).
    /// </summary>
    internal static bool Evaluate(MusketAction action, float seconds, float carry, float[] into,
        float strokeSeconds = ReloadSecondsPerCartridge)
    {
        if (RuleLog.Due("MusketPoseRules.Evaluate", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.Evaluate", RuleLog.StatusSeconds,
                $"MusketPoseRules.Evaluate(action={RuleLog.Shown(action)}, seconds={RuleLog.Shown(seconds)}, " +
                    $"carry={RuleLog.Shown(carry)}, into={RuleLog.Shown(into)})");
        }

        if (into == null || into.Length < MusketPoses.Count)
        {
            if (RuleLog.Due("MusketPoseRules.Evaluate:1", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MusketPoseRules.Evaluate:1", RuleLog.StatusSeconds,
                    $"MusketPoseRules.Evaluate: returns false because into == null || into.Length < " +
                        $"MusketPoses.Count - action={RuleLog.Shown(action)}, seconds={RuleLog.Shown(seconds)}, " +
                        $"carry={RuleLog.Shown(carry)}, into={RuleLog.Shown(into)}, " +
                        $"strokeSeconds={RuleLog.Shown(strokeSeconds)}");
            }

            return false;
        }

        float t = seconds > 0f ? seconds : 0f;
        Blend(MusketPoses.Hold, MusketPoses.Side, Clamp01(carry), into);
        switch (action)
        {
            case MusketAction.Fire:
                float k = 1f - Clamp01(t / FireSeconds);
                BlendOnto(MusketPoses.Recoil, k * k, into);
            if (RuleLog.Due("MusketPoseRules.Evaluate:67", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MusketPoseRules.Evaluate:67", RuleLog.StatusSeconds,
                    $"MusketPoseRules.Evaluate: leaves the loop / case (break) (line 67) - " +
                        $"action={RuleLog.Shown(action)}, seconds={RuleLog.Shown(seconds)}, " +
                        $"carry={RuleLog.Shown(carry)}, into={RuleLog.Shown(into)}, " +
                        $"strokeSeconds={RuleLog.Shown(strokeSeconds)}");
            }

            break;

            case MusketAction.Reload:
                float w = Clamp01(t / BlendSeconds);
                float s = Stroke(t, strokeSeconds);
                for (int i = 0; i < MusketPoses.Count; i++)
                {
                    float reload = MusketPoses.ReloadLow[i] +
                                   (MusketPoses.ReloadHigh[i] - MusketPoses.ReloadLow[i]) * s;
                    into[i] += (reload - into[i]) * w;
                }

            if (RuleLog.Due("MusketPoseRules.Evaluate:76", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MusketPoseRules.Evaluate:76", RuleLog.StatusSeconds,
                    $"MusketPoseRules.Evaluate: leaves the loop / case (break) (line 76) - " +
                        $"action={RuleLog.Shown(action)}, seconds={RuleLog.Shown(seconds)}, " +
                        $"carry={RuleLog.Shown(carry)}, into={RuleLog.Shown(into)}, " +
                        $"strokeSeconds={RuleLog.Shown(strokeSeconds)}");
            }

            break;
        }

        bool evaluate = into.Length >= MusketPoses.Count;
        if (RuleLog.Due("MusketPoseRules.Evaluate:78", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.Evaluate:78", RuleLog.StatusSeconds,
                $"MusketPoseRules.Evaluate: returns {evaluate} (line 78)");
        }

        return evaluate;
    }

    /// <summary>
    ///     Where the left hand is in the ramrod stroke of one cartridge: 0 (low) at the start and end of the 1.2 s, 1
    ///     (at the muzzle) in the middle.
    /// </summary>
    internal static float Stroke(float seconds, float strokeSeconds = ReloadSecondsPerCartridge)
    {
        if (RuleLog.Due("MusketPoseRules.Stroke", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.Stroke", RuleLog.StatusSeconds,
                $"MusketPoseRules.Stroke(seconds={RuleLog.Shown(seconds)})");
        }

        if (seconds <= 0f)
        {
            if (RuleLog.Due("MusketPoseRules.Stroke:2", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MusketPoseRules.Stroke:2", RuleLog.StatusSeconds,
                    $"MusketPoseRules.Stroke: returns 0f because seconds <= 0f - seconds={RuleLog.Shown(seconds)}, " +
                        $"strokeSeconds={RuleLog.Shown(strokeSeconds)}");
            }

            return 0f;
        }

        float len = strokeSeconds > 0.05f
            ? strokeSeconds
            : ReloadSecondsPerCartridge; // D-157: the stroke lasts what the Muskets skill gave the reload
        float u = seconds % len / len;
        float strokeResult = (float)Math.Sin(Math.PI * u);
        if (RuleLog.Due("MusketPoseRules.Stroke:88", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.Stroke:88", RuleLog.StatusSeconds,
                $"MusketPoseRules.Stroke: returns {strokeResult} (line 88)");
        }

        return strokeResult;
    }

    /// <summary>
    ///     D-155: whether the player has run long enough to lower the musket (<paramref name="runningSeconds" />: how
    ///     long the speed has stayed above <see cref="CarrySpeed" />).
    /// </summary>
    internal static bool RunsLongEnough(float runningSeconds)
    {
        bool ok = runningSeconds >= LowerAfterSeconds;
        if (RuleLog.Due("MusketPoseRules.RunsLongEnough", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.RunsLongEnough", RuleLog.StatusSeconds,
                $"MusketPoseRules.RunsLongEnough(runningSeconds={runningSeconds}): returns {ok}");
        }

        return ok;
    }

    /// <summary>
    ///     D-155: whether the musket is raised (aimed) after this frame. Running lowers it to the side; the aim click
    ///     raises it again (not while running); it stays where it is otherwise ("stays aimed until the player runs
    ///     again"). Expected outcome: the new raised state.
    /// </summary>
    internal static bool NextRaised(bool raised, bool running, bool aimClicked)
    {
        bool next = running ? false : aimClicked || raised;
        if (next != raised)
        {
            RuleLog.Verbose("MusketPoseRules.NextRaised: " + (next ? "raised" : "lowered") + " (running " + running +
                            ", aim click " + aimClicked + ")");
        }

        if (RuleLog.Due("MusketPoseRules.NextRaised", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.NextRaised", RuleLog.StatusSeconds,
                $"MusketPoseRules.NextRaised(raised={raised}, running={running}, aimClicked={aimClicked}): returns " +
                    $"{next}");
        }

        return next;
    }

    /// <summary>
    ///     The game's own animation keeps the arms (no musket pose) while the character gets up after spawning or
    ///     joining (the game's "wakeup", about 1 s) or plays a cutscene: the musket arms on top of the getting-up body
    ///     bent the musket through her (Bjornita's first pictures, user 2026-11-22).
    /// </summary>
    internal static bool GameOwnsPose(bool wakingUp, bool inCutscene, bool dodging = false)
    {
        // dodging (user 2026-11-23, dodge tests): the game's own roll plays and the musket stays in the right hand,
        // turning with it through the roll
        bool game = wakingUp || inCutscene || dodging;
        if (RuleLog.Due("MusketPoseRules.GameOwnsPose", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.GameOwnsPose", RuleLog.StatusSeconds,
                $"MusketPoseRules.GameOwnsPose(wakingUp={wakingUp}, inCutscene={inCutscene}, dodging={dodging}): " +
                    $"returns {game}");
        }

        return game;
    }

    /// <summary>D-155: the musket may fire only when it is raised and the raise animation has finished.</summary>
    /// <summary>
    ///     D-182 (user 2026-11-24, shot-002/003: walking towards the camera the musket pointed at the camera but shot
    ///     the other way): while the musket is in both hands (raised, not hanging at the right side) the character
    ///     faces the camera's aim all the time and walks sideways / backwards with the direction keys, like the game's
    ///     blocking or bow drawing. Lowered at the side (running) it turns with the walk as usual.
    /// </summary>
    internal static bool FacesAim(bool musketInHand, bool raised)
    {
        bool faces = musketInHand && raised;
        if (RuleLog.Due("MusketPoseRules.FacesAim", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.FacesAim", RuleLog.StatusSeconds,
                $"MusketPoseRules.FacesAim(musketInHand={musketInHand}, raised={raised}): returns {faces}");
        }

        return faces;
    }

    internal static bool ReadyToFire(bool raised, float carry)
    {
        bool ready = raised && Clamp01(carry) <= ReadyCarry;
        if (RuleLog.Due("MusketPoseRules.ReadyToFire", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.ReadyToFire", RuleLog.StatusSeconds,
                $"MusketPoseRules.ReadyToFire(raised={raised}, carry={carry}): returns {ready}");
        }

        return ready;
    }

    /// <summary>
    ///     D-155: whether pose muscle <paramref name="index" /> (0 .. <see cref="MusketPoses.Count" />-1, muscle
    ///     <see cref="MusketPoses.First" />+index) belongs to the LEFT arm or the left fingers (muscles 37..45 and
    ///     55..74). Those stay the game's own while the musket hangs at the side, so the left hand is free.
    /// </summary>
    internal static bool IsLeftArm(int index)
    {
        bool left = (index >= 0 && index <= 8) || (index >= 18 && index <= 37);
        if (RuleLog.Due("MusketPoseRules.IsLeftArm", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.IsLeftArm", RuleLog.StatusSeconds,
                $"MusketPoseRules.IsLeftArm(index={index}): returns {left}");
        }

        return left;
    }

    /// <summary>
    ///     D-155: how much of the authored left arm is written (1 = all, 0 = the game's animation only): none while the
    ///     musket hangs at the side, all while it is shouldered, and the reload takes the left hand to the ramrod again
    ///     even at the side. Expected outcome: 0 .. 1.
    /// </summary>
    internal static float LeftArmWeight(float carry, float reloadWeight)
    {
        float w = 1f - Clamp01(carry) * (1f - Clamp01(reloadWeight));
        if (RuleLog.Due("MusketPoseRules.LeftArmWeight", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.LeftArmWeight", RuleLog.StatusSeconds,
                $"MusketPoseRules.LeftArmWeight(carry={carry}, reloadWeight={reloadWeight}): returns {w}");
        }

        return w;
    }

    /// <summary>
    ///     How far the carry is after one frame (0 = shouldered, 1 = at the side): it goes down to the side in
    ///     <see cref="BlendSeconds" /> when the musket is lowered and up to the shoulder in <see cref="RaiseSeconds" />
    ///     (the raise animation, D-155) when it is raised.
    /// </summary>
    internal static float NextCarry(float carry, bool raised, float deltaSeconds)
    {
        if (RuleLog.Due("MusketPoseRules.NextCarry", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.NextCarry", RuleLog.StatusSeconds,
                $"MusketPoseRules.NextCarry(carry={RuleLog.Shown(carry)}, raised={raised}, " +
                    $"deltaSeconds={RuleLog.Shown(deltaSeconds)})");
        }

        float target = raised ? 0f : 1f;
        float wholeWay = raised ? RaiseSeconds : BlendSeconds;
        float step = deltaSeconds > 0f ? deltaSeconds / wholeWay : 0f;
        float c = Clamp01(carry);
        float nextCarry = c < target ? Math.Min(target, c + step) : Math.Max(target, c - step);
        if (RuleLog.Due("MusketPoseRules.NextCarry:172", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.NextCarry:172", RuleLog.StatusSeconds,
                $"MusketPoseRules.NextCarry: returns {nextCarry} (line 172)");
        }

        return nextCarry;
    }

    /// <summary>
    ///     How far the musket has moved from the aiming grip to the reload grip (0 .. 1): it goes over in
    ///     <see cref="BlendSeconds" /> when a reload begins.
    /// </summary>
    internal static float ReloadWeight(MusketAction action, float seconds)
    {
        float reloadWeightResult = action == MusketAction.Reload ? Clamp01(seconds / BlendSeconds) : 0f;
        if (RuleLog.Due("MusketPoseRules.ReloadWeight:3", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.ReloadWeight:3", RuleLog.StatusSeconds,
                $"MusketPoseRules.ReloadWeight: returns {RuleLog.Shown(reloadWeightResult)}");
        }

        return reloadWeightResult;
    }

    /// <summary>
    ///     How far the ramrod's top end stands above the muzzle at this moment of a reload (m): from
    ///     <see cref="MusketPoses.RodHigh" /> down to <see cref="MusketPoses.RodLow" /> and back, once per cartridge.
    /// </summary>
    internal static float RodAboveMuzzle(float seconds, float strokeSeconds = ReloadSecondsPerCartridge)
    {
        float rodAboveMuzzleResult = MusketPoses.RodLow + (MusketPoses.RodHigh - MusketPoses.RodLow) * Stroke(seconds,
            strokeSeconds);
        if (RuleLog.Due("MusketPoseRules.RodAboveMuzzle:5", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.RodAboveMuzzle:5", RuleLog.StatusSeconds,
                $"MusketPoseRules.RodAboveMuzzle: returns {RuleLog.Shown(rodAboveMuzzleResult)}");
        }

        return rodAboveMuzzleResult;
    }

    /// <summary>
    ///     How steady the spine is held (0 = the animation as it is, 1 = only its slow average, D-099): full while
    ///     aiming, none while running or reloading (the spine moves on purpose there), in between while the carry
    ///     blends.
    /// </summary>
    internal static float SpineSteadiness(MusketAction action, float carry)
    {
        if (RuleLog.Due("MusketPoseRules.SpineSteadiness", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.SpineSteadiness", RuleLog.StatusSeconds,
                $"MusketPoseRules.SpineSteadiness(action={RuleLog.Shown(action)}, carry={RuleLog.Shown(carry)})");
        }

        if (action == MusketAction.Reload)
        {
            if (RuleLog.Due("MusketPoseRules.SpineSteadiness:7", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MusketPoseRules.SpineSteadiness:7", RuleLog.StatusSeconds,
                    $"MusketPoseRules.SpineSteadiness: returns 0f because action == MusketAction.Reload - " +
                        $"action={RuleLog.Shown(action)}, carry={RuleLog.Shown(carry)}");
            }

            return 0f;
        }

        float spineSteadiness = 1f - Clamp01(carry);
        if (RuleLog.Due("MusketPoseRules.SpineSteadiness:189", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.SpineSteadiness:189", RuleLog.StatusSeconds,
                $"MusketPoseRules.SpineSteadiness: returns {spineSteadiness} (line 189)");
        }

        return spineSteadiness;
    }

    /// <summary>
    ///     The share of the way a slow follower moves towards its target in <paramref name="dt" /> seconds with time
    ///     constant <paramref name="seconds" /> (0 .. 1).
    /// </summary>
    internal static float FollowFactor(float dt, float seconds)
    {
        if (RuleLog.Due("MusketPoseRules.FollowFactor", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.FollowFactor", RuleLog.StatusSeconds,
                $"MusketPoseRules.FollowFactor(dt={RuleLog.Shown(dt)}, seconds={RuleLog.Shown(seconds)})");
        }

        if (dt <= 0f)
        {
            if (RuleLog.Due("MusketPoseRules.FollowFactor:8", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MusketPoseRules.FollowFactor:8", RuleLog.StatusSeconds,
                    $"MusketPoseRules.FollowFactor: returns 0f because dt <= 0f - dt={RuleLog.Shown(dt)}, " +
                        $"seconds={RuleLog.Shown(seconds)}");
            }

            return 0f;
        }

        if (seconds <= 0f)
        {
            if (RuleLog.Due("MusketPoseRules.FollowFactor:197", RuleLog.StatusSeconds))
            {
                RuleLog.Every("MusketPoseRules.FollowFactor:197", RuleLog.StatusSeconds,
                    $"MusketPoseRules.FollowFactor: returns 1f because seconds <= 0f (line 197) - " +
                        $"dt={RuleLog.Shown(dt)}, seconds={RuleLog.Shown(seconds)}");
            }

            return 1f;
        }

        float followFactor = Clamp01(1f - (float)Math.Exp(-dt / seconds));
        if (RuleLog.Due("MusketPoseRules.FollowFactor:198", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.FollowFactor:198", RuleLog.StatusSeconds,
                $"MusketPoseRules.FollowFactor: returns {followFactor} (line 198)");
        }

        return followFactor;
    }

    internal static float Clamp01(float v)
    {
        float clamp01Result;
        if (v < 0f)
        {
            clamp01Result = 0f;
        }
        else if (v > 1f)
        {
            clamp01Result = 1f;
        }
        else
        {
            clamp01Result = v;
        }

        if (RuleLog.Due("MusketPoseRules.Clamp01:9", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.Clamp01:9", RuleLog.StatusSeconds,
                $"MusketPoseRules.Clamp01: returns {RuleLog.Shown(clamp01Result)}");
        }

        return clamp01Result;
    }

    private static void Blend(float[] a, float[] b, float w, float[] into)
    {
        if (RuleLog.Due("MusketPoseRules.Blend", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.Blend", RuleLog.StatusSeconds,
                $"MusketPoseRules.Blend(a={RuleLog.Shown(a)}, b={RuleLog.Shown(b)}, w={RuleLog.Shown(w)}, " +
                    $"into={RuleLog.Shown(into)})");
        }

        for (int i = 0; i < MusketPoses.Count; i++)
        {
            into[i] = a[i] + (b[i] - a[i]) * w;
        }
    }

    private static void BlendOnto(float[] target, float w, float[] into)
    {
        if (RuleLog.Due("MusketPoseRules.BlendOnto", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.BlendOnto", RuleLog.StatusSeconds,
                $"MusketPoseRules.BlendOnto(target={RuleLog.Shown(target)}, w={RuleLog.Shown(w)}, " +
                    $"into={RuleLog.Shown(into)})");
        }

        for (int i = 0; i < MusketPoses.Count; i++)
        {
            into[i] += (target[i] - into[i]) * w;
        }
    }
}
