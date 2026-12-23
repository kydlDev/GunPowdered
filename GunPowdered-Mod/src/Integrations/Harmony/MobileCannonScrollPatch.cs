// MobileCannonScrollPatch.cs - D-104: while the local player looks at a Mobile Cannon crank, the mouse wheel turns ...

// kydl:read-only-observer - no creature is moved, commanded or spawned here; the patch only takes the mouse wheel while
// the player looks at a cannon crank

using System;
using System.Collections.Generic;
using System.Reflection;
using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Domain;
using GunPowdered.Features.MobileCannon.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     D-104: while the local player looks at a Mobile Cannon crank, the mouse wheel turns the crank (one notch per
///     frame with a wheel movement) and the game gets 0 (no camera zoom). Patches every float
///     ZInput.GetMouseScrollWheel overload.
/// </summary>
[HarmonyPatch]
internal static class MobileCannonScrollPatch
{
    private static int _lastFrame = -1;

    internal static IEnumerable<MethodBase> TargetMethods()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonScrollPatch.TargetMethods - tick {System.Environment.TickCount}");
        }

        foreach (MethodInfo m in AccessTools.GetDeclaredMethods(typeof(ZInput)))
        {
            if (m.Name == "GetMouseScrollWheel" && m.ReturnType == typeof(float) && !m.IsGenericMethod)
            {
                yield return m;
            }
        }
    }

    [HarmonyPostfix]
    private static void Postfix(ref float __result)
    {
        try
        {
            if (__result == 0f)
            {
                if (RuleLog.Due("MobileCannonScrollPatch.Postfix:33", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MobileCannonScrollPatch.Postfix:33", RuleLog.StatusSeconds,
                        $"MobileCannonScrollPatch.Postfix: returns because __result == 0f (line 33) - " +
                            $"__result={RuleLog.Shown(__result)}");
                }

                return;
            }

            var crank = MobileCannonCrank.Hovered();
            if (crank == null || crank.Aim == null)
            {
                if (RuleLog.Due("MobileCannonScrollPatch.Postfix:35", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MobileCannonScrollPatch.Postfix:35", RuleLog.StatusSeconds,
                        "MobileCannonScrollPatch.Postfix: returns because crank == null || crank.Aim == null (line " +
                            "35)");
                }

                return;
            }

            if (_lastFrame != Time.frameCount)
            {
                _lastFrame = Time.frameCount;
                int notches = MobileCannonAimRules.Notches(__result);
                bool sent = crank.Aim.Turn(notches);
                ModLog.Verbose("MobileCannonScrollPatch: wheel " + __result.ToString("0.00") + " -> " + notches +
                               " notch(es), sent " + sent);
            }

            __result = 0f;
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("MobileCannonScrollPatch: a destroyed Unity object was used - " + e.Message
                + " - the wheel goes to the game\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("MobileCannonScrollPatch: " + e.GetType().Name + ": " + e.Message
                + " - the wheel goes to the game\n" + e.StackTrace);
        }
    }
}
