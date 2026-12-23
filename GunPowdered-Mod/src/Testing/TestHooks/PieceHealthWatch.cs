// PieceHealthWatch.cs - the health of a building piece near the player

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using GunPowdered.Bootstrap;
using GunPowdered.Core;
using GunPowdered.Features.Grenades.Infrastructure;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     Reads the health of the nearest piece. Expected outcome: NaN when no such piece is near.
/// </summary>
internal static class PieceHealthWatch
{
    /// <summary>
    ///     True when the nearest piece of this prefab (within 20 m) has lost health (D-100: blasts damage buildings);
    ///     false when it is whole or missing.
    /// </summary>
    [TestHook("GunPowdered.pieceDamaged")]
    private static bool PieceDamaged(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PieceHealthWatch.PieceDamaged(prefab={prefab})");
        }

        float pct = PieceHealth(prefab);
        bool pieceDamagedResult = pct >= 0f && pct < 99.9f;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PieceHealthWatch.PieceDamaged: returns {pieceDamagedResult} (line 137)");
        }

        return pieceDamagedResult;
    }

    /// Health of the nearest piece of a prefab within 20 m, in percent (100 = untouched), or -1 when there is none.
    [TestHook("GunPowdered.pieceHealth")]
    private static float PieceHealth(string prefab)
    {
        Player p = Player.m_localPlayer;
        WearNTear best = null;
        float bestDist = 20f;
        foreach (WearNTear w in Object.FindObjectsByType<WearNTear>(FindObjectsSortMode.None))
        {
            float d = p != null ? Vector3.Distance(p.transform.position, w.transform.position) : 0f;
            if (Utils.GetPrefabName(w.gameObject) == prefab && d < bestDist)
            {
                best = w;
                bestDist = d;
            }
        }

        float pct = best != null ? best.GetHealthPercentage() * 100f : -1f;
        ModLog.Verbose("GrenadeTestHooks: pieceHealth " + prefab + " = " + pct.ToString("0.0") + " % at " +
                       bestDist.ToString("0.0") + " m");
        return pct;
    }
}
