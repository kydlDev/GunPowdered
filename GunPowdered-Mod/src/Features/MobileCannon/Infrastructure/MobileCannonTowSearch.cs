// MobileCannonTowSearch.cs - Finds the Asksvin a Mobile Cannon can be hitched to

using GunPowdered.Integrations.Valheim;
using System.Text;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     Finds the nearest harnessed Asksvin in range of a cannon's tow ring.
/// </summary>
internal static class MobileCannonTowSearch
{
    internal static AsksvinHarness Nearest(Transform ring)
    {
        AsksvinHarness best = null;
        float bestDist = -1f;
        foreach (Character c in Character.GetAllCharacters())
        {
            AsksvinHarness h = c != null ? c.GetComponent<AsksvinHarness>() : null;
            bool fits = h != null && h.Harnessed && c.IsTamed() && !c.IsDead();
            float d = fits ? TowRing.Distance(ring, c.transform) : -1f;
            if (d >= 0f && AsksvinTowRules.Nearer(d, bestDist, Range()))
            {
                best = h;
                bestDist = d;
            }
        }

        ModLog.Verbose($"MobileCannonTowSearch.Nearest: returns {(best != null ? best.name : "none")} at " +
            $"{bestDist:0.0} m");
        return best;
    }

    internal static float Range()
    {
        float rangeResult = ModSettings.MobileCannonHitchRange.Value;
        if (RuleLog.Due("MobileCannonTowSearch.Range:2", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowSearch.Range:2", RuleLog.StatusSeconds,
                $"MobileCannonTowSearch.Range: returns {RuleLog.Shown(rangeResult)}");
        }

        return rangeResult;
    }

    /// <summary>The end of the trail (the model's own point, else the cart's).</summary>
    internal static Transform FindPoint(Component cannon, Transform fallback)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTowSearch.FindPoint - tick {System.Environment.TickCount}");
        }

        foreach (Transform t in cannon.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == MobileCannonSetup.TrailName)
            {
                if (RuleLog.Due("MobileCannonTowSearch.FindPoint:1", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MobileCannonTowSearch.FindPoint:1", RuleLog.StatusSeconds,
                        $"MobileCannonTowSearch.FindPoint: returns {RuleLog.Shown(t)} because t.name == " +
                            $"MobileCannonSetup.TrailName");
                }

                return t;
            }
        }

        Transform findPoint = fallback;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTowSearch.FindPoint: returns {findPoint} (line 72)");
        }

        return findPoint;
    }
}
