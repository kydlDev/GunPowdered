// CannonLaunch.cs - Speed and direction of the Hand Cannon's shot

using GunPowdered.Integrations.Valheim;
using System;
using System.Reflection;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Grenades.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     The launch speed and the direction of the low arc for the Hand Cannon.
/// </summary>
internal static class CannonLaunch
{
    /// <summary>The ball's launch speed: the one that carries it the range at the stock's tilt (D-052).</summary>
    internal static float Speed()
    {
        float speedResult = CannonRules.SpeedForRange(ModSettings.CannonRange.Value, ModSettings.CannonGravity.Value,
            ModSettings.CannonPitch.Value);
        if (RuleLog.Due("CannonLaunch.Speed:9", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonLaunch.Speed:9", RuleLog.StatusSeconds,
                $"CannonLaunch.Speed: returns {RuleLog.Shown(speedResult)}");
        }

        return speedResult;
    }

    /// <summary>The direction of the low arc from one point to another at this speed.</summary>
    internal static Vector3 Aim(Vector3 from, Vector3 spot, float speed, out float elevation, out bool reachable)
    {
        LaunchSolution s = LaunchSolver.Solve(ToArc(from), ToArc(spot), speed, ModSettings.CannonGravity.Value,
            Time.fixedDeltaTime);
        elevation = s.ElevationDegrees;
        reachable = s.Reachable;
        var direction = new Vector3(s.Direction.X, s.Direction.Y, s.Direction.Z);
        if (RuleLog.Due("CannonLaunch.Aim", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonLaunch.Aim", RuleLog.StatusSeconds,
                $"CannonLaunch.Aim: elevation {elevation:0.0}, reachable {reachable}, returns {direction}");
        }

        return direction;
    }

    private static ArcVector ToArc(Vector3 v)
    {
        ArcVector toArcResult = new ArcVector(v.x, v.y, v.z);
        if (RuleLog.Due("CannonLaunch.ToArc:4", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonLaunch.ToArc:4", RuleLog.StatusSeconds,
                $"CannonLaunch.ToArc: returns {RuleLog.Shown(toArcResult)}");
        }

        return toArcResult;
    }
}
