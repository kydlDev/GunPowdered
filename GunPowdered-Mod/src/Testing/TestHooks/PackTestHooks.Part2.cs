// PackTestHooks.Part2.cs - more members of PackTestHooks (class split: no class over 500 lines)

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Infrastructure;
using GunPowdered.Integrations.HarmonyPatches;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

internal static partial class PackTestHooks
{
    private static DynamiteCharge NearestCharge()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("Target.NearestCharge()");
        }

        Player p = Player.m_localPlayer;
        DynamiteCharge best = null;
        float d = float.MaxValue;
        foreach (DynamiteCharge c in Object.FindObjectsByType<DynamiteCharge>(FindObjectsSortMode.None))
        {
            float x = p != null ? Vector3.Distance(c.transform.position, p.transform.position) : 0f;
            if (x < d)
            {
                d = x;
                best = c;
            }
        }

        DynamiteCharge nearestCharge = best;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Target.NearestCharge: returns {nearestCharge} (line 195)");
        }

        return nearestCharge;
    }

    // parts still standing: a MineRock5's hit areas with health left, else 1 for a whole object
    private static int Parts(GameObject go)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Target.Parts(go={go})");
        }

        if (go == null)
        {
            return 0;
        }

        MineRock5 rock = go.GetComponent<MineRock5>();
        if (rock == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("Target.Parts: returns 1 because rock == null (line 204)");
            }

            return 1;
        }

        var areas = AccessTools.Field(typeof(MineRock5), "m_hitAreas")?.GetValue(rock) as IList;
        if (areas == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("Target.Parts: returns -1 because areas == null (line 206)");
            }

            return -1;
        }

        int n = 0;
        foreach (object a in areas)
        {
            object h = a != null ? AccessTools.Field(a.GetType(), "m_health")?.GetValue(a) : null;
            if (h is float f && f > 0f)
            {
                n++;
            }
        }

        int partsResult = n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Target.Parts: returns {partsResult} (line 213)");
        }

        return partsResult;
    }
}
