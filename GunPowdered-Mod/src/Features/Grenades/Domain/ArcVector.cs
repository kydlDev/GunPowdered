// ArcVector.cs - A position or velocity for the flight maths, without Unity types (the domain stays ...

using System;
using System.Globalization;
using GunPowdered.Core;

namespace GunPowdered.Features.Grenades.Domain;

/// <summary>
///     A position or velocity for the flight maths, without Unity types (the domain stays game-free; the adapter
///     converts).
/// </summary>
internal readonly record struct ArcVector
{
    internal ArcVector(float x, float y, float z)
    {
        if (RuleLog.Due("ArcVector.ArcVector", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ArcVector.ArcVector", RuleLog.StatusSeconds,
                $"ArcVector.ArcVector: x={RuleLog.Shown(x)}, y={RuleLog.Shown(y)}, z={RuleLog.Shown(z)}");
        }

        X = x;
        Y = y;
        Z = z;
    }

    internal float X { get; }
    internal float Y { get; }
    internal float Z { get; }

    internal float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);

    /// <summary>Distance on the ground plane (y ignored).</summary>
    internal float FlatDistanceTo(ArcVector other)
    {
        if (RuleLog.Due("ArcVector.FlatDistanceTo", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ArcVector.FlatDistanceTo", RuleLog.StatusSeconds,
                $"ArcVector.FlatDistanceTo(other={RuleLog.Shown(other)})");
        }

        float dx = other.X - X, dz = other.Z - Z;
        float flatDistanceTo = (float)Math.Sqrt(dx * dx + dz * dz);
        if (RuleLog.Due("ArcVector.FlatDistanceTo:23", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ArcVector.FlatDistanceTo:23", RuleLog.StatusSeconds,
                $"ArcVector.FlatDistanceTo: returns {flatDistanceTo} (line 23)");
        }

        return flatDistanceTo;
    }

    internal float DistanceTo(ArcVector other)
    {
        float distanceToResult = (other - this).Length;
        if (RuleLog.Due("ArcVector.DistanceTo:1", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ArcVector.DistanceTo:1", RuleLog.StatusSeconds,
                $"ArcVector.DistanceTo: returns {RuleLog.Shown(distanceToResult)}");
        }

        return distanceToResult;
    }

    public static ArcVector operator +(ArcVector a, ArcVector b)
    {
        return new ArcVector(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    }

    public static ArcVector operator -(ArcVector a, ArcVector b)
    {
        return new ArcVector(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    }

    public static ArcVector operator *(ArcVector a, float f)
    {
        return new ArcVector(a.X * f, a.Y * f, a.Z * f);
    }

    public override string ToString()
    {
        string toStringResult = string.Format(CultureInfo.InvariantCulture, "({0:0.00}, {1:0.00}, {2:0.00})", X, Y, Z);
        if (RuleLog.Due("ArcVector.ToString:3", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ArcVector.ToString:3", RuleLog.StatusSeconds,
                $"ArcVector.ToString: returns {RuleLog.Shown(toStringResult)}");
        }

        return toStringResult;
    }
}
