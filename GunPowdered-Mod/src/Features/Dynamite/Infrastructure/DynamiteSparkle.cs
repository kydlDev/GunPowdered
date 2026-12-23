// DynamiteSparkle.cs - the light and the sparks of a charge

using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Dynamite.Infrastructure;

/// <summary>
///     The small lights of a charge: its sparkle before the fuse is lit, sparks while it burns. Expected outcome:
///     vanilla effects that exist are made; a missing one is left out.
/// </summary>
internal static class DynamiteSparkle
{
    private static readonly string[] SparkEffects = { "vfx_torch_hit", DynamiteSetup.QuietFuseSound };
    private const int FuseSoundEvery = 3;

    /// <summary>D-158 test hooks: whether the light red sparkle shows now, and its colour.</summary>
    internal static string Report(Transform charge)
    {
        Transform s = charge.Find(DynamiteSetup.SparkleName);
        ParticleSystem ps = s != null ? s.GetComponent<ParticleSystem>() : null;
        string r = "sparkle none";
        if (ps != null)
        {
            string seen = s.gameObject.activeInHierarchy ? "shown" : "hidden";
            r = $"sparkle {seen}, playing {ps.isPlaying}, colour {ps.main.startColor.color.ToString("0.00")}";
        }

        ModLog.Verbose("DynamiteSparkle.Report: returns " + r);
        return r;
    }

    // sparks at the end of the fuse while it burns (vanilla effects with a network view: only the owner makes them,
    // everyone sees them)
    internal static void FuseSparks(Vector3 top, int spark)
    {
        int made = 0;
        foreach (string n in SparkEffects)
        {
            GameObject fx = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(n) : null;
            bool sound = fx != null && fx.GetComponentInChildren<ZSFX>(true) != null;
            if (fx != null && (!sound || spark % FuseSoundEvery == 0))
            {
                Object.Instantiate(fx, top, Quaternion.LookRotation(Vector3.up));
                made++;
            }
        }

        if (RuleLog.Due("DynamiteSparkle.FuseSparks", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteSparkle.FuseSparks", RuleLog.StatusSeconds,
                $"DynamiteSparkle.FuseSparks: spark {spark}, {made} effect(s) made");
        }
    }
}
