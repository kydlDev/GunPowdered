// CrankPadTestHooks.cs - D-200: TestLab hooks for the Mobile Cannon crank on a gamepad (D-pad up / down while ...

using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     D-200: TestLab hooks for the Mobile Cannon crank on a gamepad (D-pad up / down while the player looks at the
///     crank).
/// </summary>
internal static class CrankPadTestHooks
{
    /// <summary>
    ///     on = the placed cannon's crank counts as looked at (the lab cannot aim at the small handle), off = the real
    ///     look again. The D-pad claim (KyPadMask) follows it. Returns "crank looked at" / "crank not looked at" / "no
    ///     cannon".
    /// </summary>
    [TestHook("GunPowdered.crankPadHover")]
    private static string Hover(int on)
    {
        GameObject cannon = MobileCannonTestHooks.Cannon;
        MobileCannonCrank crank = cannon != null ? cannon.GetComponentInChildren<MobileCannonCrank>() : null;
        if (on != 0 && crank == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("CrankPadTestHooks.Hover: returns \"no cannon\"");
            }

            return "no cannon";
        }

        MobileCannonCrank.TestHover = on != 0 ? crank : null;
        string s = on != 0 ? "crank looked at" : "crank not looked at";
        ModLog.Info("CrankPadTestHooks: " + s);
        return s;
    }
}
