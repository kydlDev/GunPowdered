using UnityEngine;
using GunPowdered.Core;
using KydlCore.Common;

namespace GunPowdered.Features.MobileCannon.Infrastructure
{
    /// <summary>The look-at handle of the Mobile Cannon's crank (D-104): its hover text shows the elevation, and while the local player looks at it the mouse wheel turns it (MobileCannonScrollPatch).</summary>
    internal sealed class MobileCannonCrank : MonoBehaviour, Hoverable
    {
        internal const string ObjectName = "gp_crank_handle";

        internal MobileCannonAim Aim { get; set; }

        public string GetHoverName() => "Elevation crank";

        public float GetHoverOffset() => 0f;

        public string GetHoverText() => "Elevation crank: " + (Aim != null ? Aim.Pitch.ToString("0") : "?") + " deg\n[<color=yellow><b>" + TurnKeys() + "</b></color>] Raise / lower the barrel";

        /// <summary>D-200: the crank's keys as the hover text shows them: the D-pad glyphs while a gamepad is in use, else the mouse wheel.</summary>
        static string TurnKeys()
        {
            bool pad = ZInput.IsGamepadActive() && Localization.instance != null;
            string keys = pad ? Localization.instance.GetBoundKeyString(PadUp, true) + " " + Localization.instance.GetBoundKeyString(PadDown, true) : "Mouse wheel";
            if (RuleLog.Due("MobileCannonCrank.TurnKeys", 2d)) ModLog.Every("MobileCannonCrank.TurnKeys", 2d, $"MobileCannonCrank.TurnKeys: returns '{keys}' (gamepad {pad})");
            return keys;
        }

        internal const string PadUp = "JoyDPadUp";
        internal const string PadDown = "JoyDPadDown";
        static bool _padClaimed;

        /// <summary>Test hook GunPowdered.crankPadHover: while set, this crank counts as the one the player looks at (the lab cannot aim at the small handle).</summary>
        internal static MobileCannonCrank TestHover { get; set; }

        void Awake()
        {
            if (RuleLog.Due("MobileCannonCrank.Awake", 2d)) ModLog.Every("MobileCannonCrank.Awake", 2d, "MobileCannonCrank.Awake()");
            if (_padClaimed) { if (RuleLog.Due("MobileCannonCrank.Awake:claimed", 5d)) ModLog.Every("MobileCannonCrank.Awake:claimed", 5d, "MobileCannonCrank.Awake: the D-pad claim is already there"); return; }
            // D-200 (user 2026-11-28 21:55): while the player looks at a crank, D-pad up / down turn it and the game gets no D-pad press (hotbar use, forsaken power, sit)
            bool up = KyPadMask.Add(PadUp, () => Hovered() != null, "the player looks at a Mobile Cannon crank");
            bool down = KyPadMask.Add(PadDown, () => Hovered() != null, "the player looks at a Mobile Cannon crank");
            _padClaimed = up && down;
            ModLog.Verbose($"MobileCannonCrank: D-pad claimed for the crank (up {up}, down {down})");
        }

        /// <summary>D-200: every frame, the crank the player looks at turns one notch per D-pad press (the game's own D-pad repeat while held).</summary>
        void Update()
        {
            if (Aim == null || Hovered() != this) { if (RuleLog.Due("MobileCannonCrank.Update:idle", 5d)) ModLog.Every("MobileCannonCrank.Update:idle", 5d, "MobileCannonCrank.Update: not looked at - nothing"); return; }
            int notches = Features.MobileCannon.Domain.MobileCannonAimRules.PadNotches(KyPadMask.RealDown(PadUp), KyPadMask.RealDown(PadDown));
            if (notches == 0) { if (RuleLog.Due("MobileCannonCrank.Update:none", 2d)) ModLog.Every("MobileCannonCrank.Update:none", 2d, "MobileCannonCrank.Update: no D-pad press"); return; }
            bool sent = Aim.Turn(notches);
            ModLog.Info($"MobileCannonCrank: D-pad {(notches > 0 ? "up" : "down")} -> {notches} notch, sent {sent}, pitch {Aim.Pitch:0.0}");
        }

        /// <summary>The crank the local player looks at right now (null when none).</summary>
        internal static MobileCannonCrank Hovered()
        {
            if (RuleLog.Due("MobileCannonCrank.Hovered", 2d)) ModLog.Every("MobileCannonCrank.Hovered", 2d, $"MobileCannonCrank.Hovered()");
            Player p = Player.m_localPlayer;
            if (TestHover != null) { if (RuleLog.Due("MobileCannonCrank.Hovered:test", 2d)) ModLog.Every("MobileCannonCrank.Hovered:test", 2d, "MobileCannonCrank.Hovered: returns the test crank"); return TestHover; }
            GameObject go = p != null ? p.GetHoverObject() : null;
            { var returnedAt26 = go != null ? go.GetComponent<MobileCannonCrank>() : null; if (RuleLog.Due("MobileCannonCrank.Hovered:26", 2d)) ModLog.Every("MobileCannonCrank.Hovered:26", 2d, $"MobileCannonCrank.Hovered: returns {returnedAt26} (line 26)"); return returnedAt26; }
        }
    }
}
