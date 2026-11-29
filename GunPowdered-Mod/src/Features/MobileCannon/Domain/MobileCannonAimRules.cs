using System;
using GunPowdered.Core;

namespace GunPowdered.Features.MobileCannon.Domain
{
    /// <summary>
    /// The Mobile Cannon's elevation crank (D-104: look at the crank, the mouse wheel turns it; the barrel stays where it was set). Pure, so the unit tests
    /// check it: one wheel notch is one step, the pitch stays inside its limits, and the crank and the elevating screw follow the pitch.
    /// </summary>
    internal static class MobileCannonAimRules
    {
        /// <summary>How far the crank turns per degree of barrel elevation (a screw: many crank turns for little elevation).</summary>
        internal const float CrankDegreesPerPitch = 30f;

        /// <summary>How far the breech end over the screw is from the trunnions (m): the screw sinks by this x sin(pitch).</summary>
        internal const float BreechArm = 0.43f;

        /// <summary>The new pitch after <paramref name="notches"/> wheel notches (+ = muzzle up), <paramref name="step"/> degrees each, kept inside min .. max.</summary>
        internal static float Turn(float pitch, int notches, float step, float min, float max)
        {
            if (RuleLog.Due("MobileCannonAimRules.Turn", 2d)) RuleLog.Every("MobileCannonAimRules.Turn", 2d, $"MobileCannonAimRules.Turn(pitch={RuleLog.Shown(pitch)}, notches={RuleLog.Shown(notches)}, step={RuleLog.Shown(step)}, min={RuleLog.Shown(min)}, max={RuleLog.Shown(max)})");
            float lo = Math.Min(min, max), hi = Math.Max(min, max);
            float next = pitch + notches * Math.Abs(step);
            { var returnedAt24 = next < lo ? lo : next > hi ? hi : next; if (RuleLog.Due("MobileCannonAimRules.Turn:24", 2d)) RuleLog.Every("MobileCannonAimRules.Turn:24", 2d, $"MobileCannonAimRules.Turn: returns {returnedAt24} (line 24)"); return returnedAt24; }
        }

        /// <summary>Wheel notches from the game's scroll value (one notch per sign; 0 when it did not move).</summary>
        internal static int Notches(float scroll) => scroll > 0.001f ? 1 : scroll < -0.001f ? -1 : 0;

        /// <summary>D-200: crank notches from the gamepad D-pad this frame (up = +1 like the wheel up, down = -1, both or neither = 0).</summary>
        internal static int PadNotches(bool up, bool down)
        {
            int notches = up == down ? 0 : up ? 1 : -1;
            if (RuleLog.Due("MobileCannonAimRules.PadNotches", 2d)) RuleLog.Every("MobileCannonAimRules.PadNotches", 2d, $"MobileCannonAimRules.PadNotches(up={up}, down={down}): returns {notches}");
            return notches;
        }

        /// <summary>The crank's turn in degrees for a pitch.</summary>
        internal static float CrankAngle(float pitch) => pitch * CrankDegreesPerPitch;

        /// <summary>How far the elevating screw sinks for a pitch (m; negative pitch raises it).</summary>
        internal static float ScrewDrop(float pitch) => BreechArm * (float)Math.Sin(pitch * Math.PI / 180.0);
    }
}
