// MusketMuzzle.cs - smoke, flash and spread at the musket's muzzle

using System;
using System.Collections.Generic;
using System.Globalization;
using GunPowdered.Core;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace GunPowdered.Features.Musket.Infrastructure;

/// <summary>
///     The musket's muzzle: its effects and the spread of a shot. Expected outcome: the vanilla effects that exist play
///     once per shot.
/// </summary>
internal static class MusketMuzzle
{
    private const float SmallestSquare = 1e-6f;
    private static readonly string[] MuzzleEffects = { "fx_turret_fire", "vfx_arbalest_fire", "sfx_arbalest_fire" };

    internal static Vector3 Spread(Vector3 aim, float degrees)
    {
        if (RuleLog.Due("MusketBulletTrace.Spread", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.Spread", RuleLog.StatusSeconds,
                $"MusketBulletTrace.Spread(aim={RuleLog.Shown(aim)}, degrees={RuleLog.Shown(degrees)})");
        }

        var side = Vector3.Cross(aim, Vector3.up);
        if (side.sqrMagnitude < SmallestSquare)
        {
            side = Vector3.right;
        }

        Vector3 d = Quaternion.AngleAxis(Random.Range(-degrees, degrees), side) * aim;
        Vector3 spread = (Quaternion.AngleAxis(Random.Range(-degrees, degrees), Vector3.up) * d).normalized;
        if (RuleLog.Due("MusketBulletTrace.Spread:189", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.Spread:189", RuleLog.StatusSeconds,
                $"MusketBulletTrace.Spread: returns {spread} (line 189)");
        }

        return spread;
    }

    internal static int PlayMuzzle(Vector3 at, Vector3 forward)
    {
        if (RuleLog.Due("MusketBulletTrace.PlayMuzzle", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.PlayMuzzle", RuleLog.StatusSeconds,
                $"MusketBulletTrace.PlayMuzzle(at={RuleLog.Shown(at)}, forward={RuleLog.Shown(forward)})");
        }

        if (ZNetScene.instance == null)
        {
            if (RuleLog.Due("MusketMuzzle.PlayMuzzle:5", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketMuzzle.PlayMuzzle:5", RuleLog.StatusSeconds,
                    $"MusketMuzzle.PlayMuzzle: returns 0 because ZNetScene.instance == null - " +
                        $"at={RuleLog.Shown(at)}, forward={RuleLog.Shown(forward)}");
            }

            return 0;
        }

        int made = 0;
        foreach (string n in MuzzleEffects)
        {
            GameObject fx = ZNetScene.instance.GetPrefab(n);
            if (fx == null)
            {
                if (RuleLog.Due("MusketBulletTrace.PlayMuzzle:200", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MusketBulletTrace.PlayMuzzle:200", RuleLog.StatusSeconds,
                        "MusketBulletTrace.PlayMuzzle: skips to the next item (continue) because fx == null (line " +
                            "200)");
                }

                continue;
            }

            Object.Instantiate(fx, at, Quaternion.LookRotation(forward));
            made++;
        }

        int playMuzzle = made;
        if (RuleLog.Due("MusketBulletTrace.PlayMuzzle:204", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.PlayMuzzle:204", RuleLog.StatusSeconds,
                $"MusketBulletTrace.PlayMuzzle: returns {playMuzzle} (line 204)");
        }

        return playMuzzle;
    }
}
