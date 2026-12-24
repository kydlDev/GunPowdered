// MobileCannonAimRules.cs - The Mobile Cannon's elevation crank (D-104: look at the crank, the mouse wheel turns ...

using System;

namespace GunPowdered.Features.MobileCannon.Domain;

/// <summary>
///     The Mobile Cannon's elevation crank (D-104: look at the crank, the mouse wheel turns it; the barrel stays where
///     it was set). Pure, so the unit tests check it: one wheel notch is one step, the pitch stays inside its limits,
///     and the crank and the elevating screw follow the pitch.
/// </summary>
internal static class MobileCannonAimRules
{
    private const float SmallestScroll = 0.001f;

    /// <summary>
    ///     How far the crank turns per degree of barrel elevation (a screw: many crank turns for little elevation).
    /// </summary>
    internal const float CrankDegreesPerPitch = 30f;

    /// <summary>
    ///     How far the breech end over the screw is from the trunnions (m): the screw sinks by this x sin(pitch).
    /// </summary>
    internal const float BreechArm = 0.43f;

    /// <summary>
    ///     The new pitch after <paramref name="notches" /> wheel notches (+ = muzzle up), <paramref name="step" />
    ///     degrees each, kept inside min .. max.
    /// </summary>
    internal static float Turn(float pitch, int notches, float step, float min, float max)
    {
        if (RuleLog.Take("MobileCannonAimRules.Turn", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonAimRules.Turn", RuleLog.StatusSeconds,
                $"MobileCannonAimRules.Turn(pitch={RuleLog.Shown(pitch)}, notches={RuleLog.Shown(notches)}, " +
                $"step={RuleLog.Shown(step)}, min={RuleLog.Shown(min)}, max={RuleLog.Shown(max)})");
        }

        float lo = Math.Min(min, max), hi = Math.Max(min, max);
        float next = pitch + notches * Math.Abs(step);
        float turnResult;
        if (next < lo)
        {
            turnResult = lo;
        }
        else if (next > hi)
        {
            turnResult = hi;
        }
        else
        {
            turnResult = next;
        }

        if (RuleLog.Take("MobileCannonAimRules.Turn:24", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonAimRules.Turn:24", RuleLog.StatusSeconds,
                $"MobileCannonAimRules.Turn: returns {turnResult} (line 24)");
        }

        return turnResult;
    }

    /// <summary>Wheel notches from the game's scroll value (one notch per sign; 0 when it did not move).</summary>
    internal static int Notches(float scroll)
    {
        int notchesResult;
        if (scroll > SmallestScroll)
        {
            notchesResult = 1;
        }
        else if (scroll < -SmallestScroll)
        {
            notchesResult = -1;
        }
        else
        {
            notchesResult = 0;
        }

        if (RuleLog.Take("MobileCannonAimRules.Notches:1", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonAimRules.Notches:1", RuleLog.StatusSeconds,
                $"MobileCannonAimRules.Notches: returns {RuleLog.Shown(notchesResult)}");
        }

        return notchesResult;
    }

    /// <summary>
    ///     D-200: crank notches from the gamepad D-pad this frame (up = +1 like the wheel up, down = -1, both or
    ///     neither = 0).
    /// </summary>
    internal static int PadNotches(bool up, bool down)
    {
        int notches;
        if (up == down)
        {
            notches = 0;
        }
        else if (up)
        {
            notches = 1;
        }
        else
        {
            notches = -1;
        }

        if (RuleLog.Take("MobileCannonAimRules.PadNotches", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonAimRules.PadNotches", RuleLog.StatusSeconds,
                $"MobileCannonAimRules.PadNotches(up={up}, down={down}): returns {notches}");
        }

        return notches;
    }

    /// <summary>The crank's turn in degrees for a pitch.</summary>
    internal static float CrankAngle(float pitch)
    {
        float crankAngleResult = pitch * CrankDegreesPerPitch;
        if (RuleLog.Take("MobileCannonAimRules.CrankAngle:3", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonAimRules.CrankAngle:3", RuleLog.StatusSeconds,
                $"MobileCannonAimRules.CrankAngle: returns {RuleLog.Shown(crankAngleResult)}");
        }

        return crankAngleResult;
    }

    /// <summary>How far the elevating screw sinks for a pitch (m; negative pitch raises it).</summary>
    internal static float ScrewDrop(float pitch)
    {
        float screwDropResult = BreechArm * (float)Math.Sin(pitch * Math.PI / 180.0);
        if (RuleLog.Take("MobileCannonAimRules.ScrewDrop:5", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MobileCannonAimRules.ScrewDrop:5", RuleLog.StatusSeconds,
                $"MobileCannonAimRules.ScrewDrop: returns {RuleLog.Shown(screwDropResult)}");
        }

        return screwDropResult;
    }
}
