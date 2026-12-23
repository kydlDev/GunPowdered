// CannonBallInHand.cs - the ball a gunner holds while loading

using System.Reflection;
using HarmonyLib;
using System;
using System.Collections;
using System.Globalization;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Grenades.Domain;
using GunPowdered.Features.Skilling.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     Shows the ball in the gunner's hand. Expected outcome: true when the game's own item visual was used.
/// </summary>
internal static class CannonBallInHand
{
    // the cast ball shows in the right hand for the loading time, for everybody (the game's own "use item" hand visual,
    // as for a feast)
    internal static bool ShowBallInHand(Player p, float seconds, string ballPrefab)
    {
        GameObject ball = ObjectDB.instance != null
            ? ObjectDB.instance.GetItemPrefab(CannonAmmoRules.LoadedOrOld(ballPrefab))
            : null;
        if (UseHandVisual == null || ball == null)
        {
            if (RuleLog.Due("CannonBallInHand.ShowBallInHand:284", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallInHand.ShowBallInHand:284", RuleLog.StatusSeconds,
                    "CannonBallInHand.ShowBallInHand: returns false because UseHandVisual == null || ball == null " +
                        "(line 284)");
            }

            return false;
        }

        try
        {
            UseHandVisual.Invoke(p, new object[] { ball, seconds });
            if (RuleLog.Due("CannonBallInHand.ShowBallInHand:288", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallInHand.ShowBallInHand:288", RuleLog.StatusSeconds,
                    $"CannonBallInHand.ShowBallInHand: returns true (line 288) - p={RuleLog.Shown(p)}, " +
                        $"seconds={RuleLog.Shown(seconds)}, ballPrefab={RuleLog.Shown(ballPrefab)}");
            }

            return true;
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn(
                "CannonMount: the ball could not be shown in the hand: MissingReferenceException - a destroyed Unity " +
                    "object was used - " +
                (e.InnerException ?? e).Message + "\n" + e.StackTrace);
            return false;
        }
        catch (Exception e)
        {
            ModLog.Warn("CannonMount: the ball could not be shown in the hand: " + (e.InnerException ?? e).Message +
                        "\n" + e.StackTrace);
            return false;
        }
    }

    private static readonly MethodInfo UseHandVisual = AccessTools.Method(typeof(Humanoid), "SetUseHandVisual");
}
