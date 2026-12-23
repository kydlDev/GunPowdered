// CannonLoading.cs - What loading the Hand Cannon takes, and the burning fuse

using GunPowdered.Integrations.Valheim;
using System;
using System.Reflection;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Skilling.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     What loading the Hand Cannon needs and how long it takes, and whether a lit fuse still burns.
/// </summary>
internal static class CannonLoading
{
    internal static bool FuseBurning(long fuse)
    {
        if (RuleLog.Due("CannonLoading.FuseBurning", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonLoading.FuseBurning", RuleLog.StatusSeconds,
                $"CannonLoading.FuseBurning(fuse={RuleLog.Shown(fuse)})");
        }

        if (fuse == 0L || ZNet.instance == null)
        {
            if (RuleLog.Due("CannonLoading.FuseBurning:7", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonLoading.FuseBurning:7", RuleLog.StatusSeconds,
                    $"CannonLoading.FuseBurning: returns false because fuse == 0L || ZNet.instance == null - " +
                        $"fuse={RuleLog.Shown(fuse)}");
            }

            return false;
        }

        double since = ZNet.instance.GetTimeSeconds() - fuse / 1000d;
        bool fuseBurning = since >= 0d && since < ModSettings.CannonFuseSeconds.Value;
        if (RuleLog.Due("CannonLoading.FuseBurning:100", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonLoading.FuseBurning:100", RuleLog.StatusSeconds,
                $"CannonLoading.FuseBurning: returns {fuseBurning} (line 100)");
        }

        return fuseBurning;
    }

    internal static int PowderPerShot()
    {
        int powderPerShotResult = Mathf.Max(1, Mathf.RoundToInt(ModSettings.CannonPowderPerShot.Value));
        if (RuleLog.Due("CannonLoading.PowderPerShot:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonLoading.PowderPerShot:1", RuleLog.StatusSeconds,
                $"CannonLoading.PowderPerShot: returns {RuleLog.Shown(powderPerShotResult)}");
        }

        return powderPerShotResult;
    }

    /// <summary>Why this player cannot load a cannon in this state (null when he can).</summary>
    internal static string WhyNotLoad(Player p, CannonStatus s)
    {
        Inventory inv = p.GetInventory();
        string why = CannonStateRules.WhyNotLoad(s, CannonInventory.Count(inv, GunPowderedPrefabs.Gunpowder),
            PowderPerShot(),
            CannonAmmoRules.CountTaken(CannonAmmoRules.HandCannonMinTier, CannonInventory.BallsCarried(inv)));
        ModLog.Verbose($"CannonLoading.WhyNotLoad: {s}, returns {why ?? "nothing in the way"}");
        return why;
    }

    /// <summary>How long this player loads: the setting, shorter with the Cannons skill.</summary>
    internal static float LoadSeconds(Player p)
    {
        float seconds = SkillRules.CannonLoadSeconds(ModSettings.CannonLoadSeconds.Value,
            GunSkills.Level(p, GunSkills.Cannons));
        ModLog.Verbose($"CannonLoading.LoadSeconds: returns {seconds:0.0}");
        return seconds;
    }
}
