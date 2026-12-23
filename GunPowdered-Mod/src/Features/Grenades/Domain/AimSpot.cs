// AimSpot.cs - Where the player wants the grenade to land, relative to the player and the way the ...

using System.Globalization;
using GunPowdered.Core;

namespace GunPowdered.Features.Grenades.Domain;

/// <summary>
///     Where the player wants the grenade to land, relative to the player and the way the (frozen) camera faces
///     (D-050): a distance on the ground and a sideways swing in degrees (positive = right). The mouse moves it while
///     the left button is held; the camera does not turn.
/// </summary>
internal readonly record struct AimSpot
{
    internal AimSpot(float distance, float sideDegrees)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"AimSpot.AimSpot(distance={RuleLog.Shown(distance)}, sideDegrees={RuleLog.Shown(sideDegrees)})");
        }

        Distance = distance;
        SideDegrees = sideDegrees;
    }

    internal float Distance { get; }
    internal float SideDegrees { get; }

    /// <summary>
    ///     The spot where the arc already points when aiming starts, kept inside the limits (D-050: nothing jumps when
    ///     the button goes down).
    /// </summary>
    internal static AimSpot Start(float distance, AimTuning tuning)
    {
        AimSpot startResult = new AimSpot(Clamp(distance, tuning.MinDistance, tuning.MaxDistance), 0f);
        if (RuleLog.Due("AimSpot.Start:1", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AimSpot.Start:1", RuleLog.StatusSeconds,
                $"AimSpot.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    /// <summary>
    ///     Moves the spot by one mouse movement: up/down = farther/nearer, right/left = swing right/left. Expected
    ///     outcome: the new spot, never outside MinDistance..MaxDistance or +-MaxSideDegrees.
    /// </summary>
    internal AimSpot Move(float mouseRight, float mouseUp, AimTuning tuning)
    {
        AimSpot moveResult = new AimSpot(
            Clamp(Distance + mouseUp * tuning.MetersPerUnit, tuning.MinDistance, tuning.MaxDistance),
            Clamp(SideDegrees + mouseRight * tuning.DegreesPerUnit, -tuning.MaxSideDegrees, tuning.MaxSideDegrees));
        if (RuleLog.Due("AimSpot.Move:3", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AimSpot.Move:3", RuleLog.StatusSeconds,
                $"AimSpot.Move: returns {RuleLog.Shown(moveResult)}");
        }

        return moveResult;
    }

    private static float Clamp(float v, float min, float max)
    {
        float clampResult;
        if (v < min)
        {
            clampResult = min;
        }
        else if (v > max)
        {
            clampResult = max;
        }
        else
        {
            clampResult = v;
        }

        if (RuleLog.Due("AimSpot.Clamp:5", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AimSpot.Clamp:5", RuleLog.StatusSeconds,
                $"AimSpot.Clamp: returns {RuleLog.Shown(clampResult)}");
        }

        return clampResult;
    }

    public override string ToString()
    {
        string toStringResult = string.Format(CultureInfo.InvariantCulture, "{0:0.0} m, {1:0.0} deg", Distance,
            SideDegrees);
        if (RuleLog.Due("AimSpot.ToString:7", RuleLog.StatusSeconds))
        {
            RuleLog.Every("AimSpot.ToString:7", RuleLog.StatusSeconds,
                $"AimSpot.ToString: returns {RuleLog.Shown(toStringResult)}");
        }

        return toStringResult;
    }
}
