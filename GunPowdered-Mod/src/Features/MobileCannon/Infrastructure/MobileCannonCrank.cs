// MobileCannonCrank.cs - The look-at handle of the Mobile Cannon's crank (D-104): its hover text shows the ...

using System;
using GunPowdered.Features.MobileCannon.Domain;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     The look-at handle of the Mobile Cannon's crank (D-104): its hover text shows the elevation, and while the local
///     player looks at it the mouse wheel turns it (MobileCannonScrollPatch).
/// </summary>
internal sealed class MobileCannonCrank : MonoBehaviour, Hoverable
{
    private const double IdleLogSeconds = 5d;

    internal const string ObjectName = "gp_crank_handle";

    internal const string PadUp = "JoyDPadUp";
    internal const string PadDown = "JoyDPadDown";
    private static bool _padClaimed;

    internal MobileCannonAim Aim { get; set; }

    /// <summary>
    ///     Test hook GunPowdered.crankPadHover: while set, this crank counts as the one the player looks at (the lab
    ///     cannot aim at the small handle).
    /// </summary>
    internal static MobileCannonCrank TestHover { get; set; }

    private void Awake()
    {
        if (RuleLog.Take("MobileCannonCrank.Awake", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonCrank.Awake", RuleLog.StatusSeconds,
                $"MobileCannonCrank.Awake - tick {Environment.TickCount}");
        }

        if (_padClaimed)
        {
            if (RuleLog.Take("MobileCannonCrank.Awake:claimed", IdleLogSeconds))
            {
                ModLog.Every("MobileCannonCrank.Awake:claimed", IdleLogSeconds,
                    $"MobileCannonCrank.Awake: the D-pad claim is already there - tick {Environment.TickCount}");
            }

            return;
        }

        ClaimPad();
    }

    /// <summary>
    ///     D-200: every frame, the crank the player looks at turns one notch per D-pad press (the game's own D-pad
    ///     repeat while held).
    /// </summary>
    private void Update()
    {
        if (Aim == null || Hovered() != this)
        {
            if (RuleLog.Take("MobileCannonCrank.Update:idle", IdleLogSeconds))
            {
                ModLog.Every("MobileCannonCrank.Update:idle", IdleLogSeconds,
                    $"MobileCannonCrank.Update: not looked at - nothing - tick {Environment.TickCount}");
            }

            return;
        }

        int notches = MobileCannonAimRules.PadNotches(KyPadMask.RealDown(PadUp), KyPadMask.RealDown(PadDown));
        if (notches == 0)
        {
            if (RuleLog.Take("MobileCannonCrank.Update:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonCrank.Update:none", RuleLog.StatusSeconds,
                    $"MobileCannonCrank.Update: no D-pad press - tick {Environment.TickCount}");
            }

            return;
        }

        bool sent = Aim.Turn(notches);
        ModLog.Info(
            $"MobileCannonCrank: D-pad {(notches > 0 ? "up" : "down")} -> {notches} notch, sent {sent}, pitch " +
            $"{Aim.Pitch:0.0}");
    }

    public string GetHoverName()
    {
        if (RuleLog.Take("MobileCannonCrank.GetHoverName:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonCrank.GetHoverName:1", RuleLog.StatusSeconds,
                $"MobileCannonCrank.GetHoverName: returns 'Elevation crank' - tick {Environment.TickCount}");
        }

        return PlayerText.Shown("Elevation crank");
    }

    public float GetHoverOffset()
    {
        if (RuleLog.Take("MobileCannonCrank.GetHoverOffset:2", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonCrank.GetHoverOffset:2", RuleLog.StatusSeconds,
                $"MobileCannonCrank.GetHoverOffset: returns 0f - tick {Environment.TickCount}");
        }

        return 0f;
    }

    public string GetHoverText()
    {
        string getHoverTextResult = PlayerText.Shown("Elevation crank: " + (Aim != null ? Aim.Pitch.ToString("0") : "?")
                                                                         + " deg\n[<color=yellow><b>" +
                                                                         TurnKeys() +
                                                                         "</b></color>] Raise / lower the barrel");
        if (RuleLog.Take("MobileCannonCrank.GetHoverText:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonCrank.GetHoverText:3", RuleLog.StatusSeconds,
                $"MobileCannonCrank.GetHoverText: returns {RuleLog.Shown(getHoverTextResult)}");
        }

        return getHoverTextResult;
    }

    private static void ClaimPad()
    {
        // D-200 (user 2026-11-28 21:55): while the player looks at a crank, D-pad up / down turn it and the game gets
        // no D-pad press (hotbar use, forsaken power, sit)
        bool up = KyPadMask.Add(PadUp, () => Hovered() != null, "the player looks at a Mobile Cannon crank");
        bool down = KyPadMask.Add(PadDown, () => Hovered() != null, "the player looks at a Mobile Cannon crank");
        _padClaimed = up && down;
        ModLog.Verbose($"MobileCannonCrank: D-pad claimed for the crank (up {up}, down {down})");
    }

    /// <summary>
    ///     D-200: the crank's keys as the hover text shows them: the D-pad glyphs while a gamepad is in use, else the
    ///     mouse wheel.
    /// </summary>
    private static string TurnKeys()
    {
        bool pad = ZInput.IsGamepadActive() && Localization.instance != null;
        string keys = pad
            ? Localization.instance.GetBoundKeyString(PadUp, true) + " " +
              Localization.instance.GetBoundKeyString(PadDown, true)
            : PlayerText.Shown("Mouse wheel");
        if (RuleLog.Take("MobileCannonCrank.TurnKeys", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonCrank.TurnKeys", RuleLog.StatusSeconds,
                $"MobileCannonCrank.TurnKeys: returns '{keys}' (gamepad {pad})");
        }

        return keys;
    }

    /// <summary>The crank the local player looks at right now (null when none).</summary>
    internal static MobileCannonCrank Hovered()
    {
        if (RuleLog.Take("MobileCannonCrank.Hovered", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonCrank.Hovered", RuleLog.StatusSeconds,
                $"MobileCannonCrank.Hovered - tick {Environment.TickCount}");
        }

        Player p = Player.m_localPlayer;
        if (TestHover != null)
        {
            if (RuleLog.Take("MobileCannonCrank.Hovered:test", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonCrank.Hovered:test", RuleLog.StatusSeconds,
                    $"MobileCannonCrank.Hovered: returns the test crank - tick {Environment.TickCount}");
            }

            return TestHover;
        }

        GameObject go = p != null ? p.GetHoverObject() : null;
        MobileCannonCrank hovered = go != null ? go.GetComponent<MobileCannonCrank>() : null;
        if (RuleLog.Take("MobileCannonCrank.Hovered:26", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonCrank.Hovered:26", RuleLog.StatusSeconds,
                $"MobileCannonCrank.Hovered: returns {hovered} (line 26)");
        }

        return hovered;
    }
}
