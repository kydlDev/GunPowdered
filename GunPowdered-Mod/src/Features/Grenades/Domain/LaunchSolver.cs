// LaunchSolver.cs - The launch direction that makes a grenade of fixed speed land on a chosen spot ...

using System;
using GunPowdered.Core;

namespace GunPowdered.Features.Grenades.Domain;

/// <summary>
///     The launch direction that makes a grenade of fixed speed land on a chosen spot (D-050), for the flight
///     ThrowArcRules steps (gravity, no drag): the low arc of the classic projectile equation. The game steps the
///     flight in whole physics steps (velocity first, then position), which is the exact parabola with a vertical speed
///     lowered by gravity x step / 2; the step-aware Solve folds that in so shallow landings are not missed. Pure.
/// </summary>
internal static class LaunchSolver
{
    /// Closer than this (flat metres) the spot is straight above / below the thrower: throw straight up.
    internal const float MinFlatDistance = 0.01f;

    /// How often the step correction is repeated (the flight time it needs depends on the angle it corrects); 3 is
    /// converged far below a millimetre.
    private const int Refinements = 3;

    /// <summary>The exact parabola (no physics step): see the overload with a step.</summary>
    internal static LaunchSolution Solve(ArcVector spawn, ArcVector target, float speed, float gravity)
    {
        LaunchSolution solveResult = Solve(spawn, target, speed, gravity, 0f);
        if (RuleLog.Due("LaunchSolver.Solve:1", RuleLog.StatusSeconds))
        {
            RuleLog.Every("LaunchSolver.Solve:1", RuleLog.StatusSeconds,
                $"LaunchSolver.Solve: returns {RuleLog.Shown(solveResult)}");
        }

        return solveResult;
    }

    /// <summary>
    ///     The direction from spawn that lands on target at the given speed (m/s) and gravity (m/s per second) when the
    ///     flight is stepped every step seconds (0 = exact parabola). Expected outcome: the low arc when the spot is
    ///     within reach; otherwise (Reachable false) the angle that goes farthest towards it.
    /// </summary>
    internal static LaunchSolution Solve(ArcVector spawn, ArcVector target, float speed, float gravity, float step)
    {
        if (RuleLog.Due("LaunchSolver.Solve", RuleLog.StatusSeconds))
        {
            RuleLog.Every("LaunchSolver.Solve", RuleLog.StatusSeconds,
                $"LaunchSolver.Solve(spawn={RuleLog.Shown(spawn)}, target={RuleLog.Shown(target)}, " +
                    $"speed={RuleLog.Shown(speed)}, gravity={RuleLog.Shown(gravity)}, step={RuleLog.Shown(step)})");
        }

        if (speed <= 0f)
        {
            RuleLog.Verbose($"LaunchSolver: refuses speed {RuleLog.Shown(speed)}");
            throw new ArgumentOutOfRangeException(nameof(speed), speed, "the speed must be above 0");
        }

        if (gravity <= 0f)
        {
            if (RuleLog.Due("LaunchSolver.Solve:31", RuleLog.StatusSeconds))
            {
                RuleLog.Every("LaunchSolver.Solve:31", RuleLog.StatusSeconds,
                    "LaunchSolver.Solve: throws new ArgumentOutOfRangeException(nameof(gravity), gravity, \"the " +
                        "gravity must be  because gravity <= 0f (line 31)");
            }

            RuleLog.Verbose($"LaunchSolver: refuses gravity {RuleLog.Shown(gravity)}");
            throw new ArgumentOutOfRangeException(nameof(gravity), gravity, "the gravity must be above 0");
        }

        if (step < 0f)
        {
            if (RuleLog.Due("LaunchSolver.Solve:32", RuleLog.StatusSeconds))
            {
                RuleLog.Every("LaunchSolver.Solve:32", RuleLog.StatusSeconds,
                    "LaunchSolver.Solve: throws new ArgumentOutOfRangeException(nameof(step), step, \"the step must " +
                        "not be negat because step < 0f (line 32)");
            }

            RuleLog.Verbose($"LaunchSolver: refuses step {RuleLog.Shown(step)}");
            throw new ArgumentOutOfRangeException(nameof(step), step, "the step must not be negative");
        }

        float flat = spawn.FlatDistanceTo(target);
        if (flat < MinFlatDistance)
        {
            var solve = new LaunchSolution(new ArcVector(0f, 1f, 0f), 90f, true);
            if (RuleLog.Due("LaunchSolver.Solve:35", RuleLog.StatusSeconds))
            {
                RuleLog.Every("LaunchSolver.Solve:35", RuleLog.StatusSeconds,
                    $"LaunchSolver.Solve: returns {solve} because flat < MinFlatDistance (line 35)");
            }

            return solve;
        }

        double v = speed, g = gravity, d = flat, dy = target.Y - spawn.Y;
        bool reachable;
        double elevation = Elevation(v, g, d, dy, out reachable);
        double lowering = g * step / 2d; // the vertical speed the step costs
        for (int i = 0; i < Refinements && step > 0f && reachable; i++)
        {
            double seconds = d / (v * Math.Cos(elevation));
            elevation = Elevation(v, g, d, dy + lowering * seconds, out reachable);
        }

        float fx = (target.X - spawn.X) / flat, fz = (target.Z - spawn.Z) / flat;
        float cos = (float)Math.Cos(elevation);
        var direction = new ArcVector(fx * cos, (float)Math.Sin(elevation), fz * cos);
        var solveResult = new LaunchSolution(direction, (float)(elevation * 180d / Math.PI), reachable);
        if (RuleLog.Due("LaunchSolver.Solve:50", RuleLog.StatusSeconds))
        {
            RuleLog.Every("LaunchSolver.Solve:50", RuleLog.StatusSeconds,
                $"LaunchSolver.Solve: returns {solveResult} (line 50)");
        }

        return solveResult;
    }

    // the low-arc angle for a spot d metres away and dy metres higher; out of reach: the angle that goes farthest
    // towards it
    private static double Elevation(double v, double g, double d, double dy, out bool reachable)
    {
        if (RuleLog.Due("LaunchSolver.Elevation", RuleLog.StatusSeconds))
        {
            RuleLog.Every("LaunchSolver.Elevation", RuleLog.StatusSeconds,
                $"LaunchSolver.Elevation(v={RuleLog.Shown(v)}, g={RuleLog.Shown(g)}, d={RuleLog.Shown(d)}, " +
                    $"dy={RuleLog.Shown(dy)})");
        }

        double v2 = v * v;
        double discriminant = v2 * v2 - g * (g * d * d + 2d * dy * v2);
        reachable = discriminant >= 0d;
        double tan = reachable ? (v2 - Math.Sqrt(discriminant)) / (g * d) : v2 / (g * d);
        double elevationResult = Math.Atan(tan);
        if (RuleLog.Due("LaunchSolver.Elevation:61", RuleLog.StatusSeconds))
        {
            RuleLog.Every("LaunchSolver.Elevation:61", RuleLog.StatusSeconds,
                $"LaunchSolver.Elevation: returns {elevationResult} (line 61)");
        }

        return elevationResult;
    }
}
