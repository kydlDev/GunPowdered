// CaveSpots.cs - the real caves of the lab world that the cave run visits

using System;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     The real caves of the lab world (seed TestWorld, user 2026-11-23, checked by survey-world-spots a18spots2;
///     Claude\shared\TestLab\templates\README.md "Known spots"): the run visits these instead of generating caves next
///     to the arena spot, whose place moved with the lab start (a17/a18: a generated crypt on a hill had no entrance, 7
///     of 8). Same caves every run. Position = the location's own position (x, ground y, z).
/// </summary>
internal static class CaveSpots
{
    private static readonly Vector3[] TrollCaves =
    {
        new(-2169, 37, -2883), new(-1913, 46, -3142), new(-2172, 54, -3261),
        new(-1657, 37, -3330),
        new(-1157, 35, -4860), new(133, 41, -3646), new(1032, 33, -1145),
        new(-261, 55, -827)
    };

    private static readonly Vector3[] Crypts =
    {
        new(-575, 31, 323), new(-770, 33, 117), new(-1090, 48, 327),
        new(2299, 54, 5374), // #3 Hildir_crypt
        new(-1015, 50, 67), new(-1082, 44, -71), new(-1223, 50, 118),
        new(-1410, 58, 201)
    };

    private static readonly Vector3[] MountainCaves =
    {
        new(-1216, 132, 960), new(-1408, 315, 960),
        new(-1344, 270, 832), // #2 Hildir_cave
        new(-1344, 236, 768), new(-1408, 130, 1216), new(-1600, 226, 768),
        new(-1728, 132, 896), new(-1472, 146, 384)
    };

    /// <summary>The known places of this kind of cave; none for a name the run does not know.</summary>
    internal static Vector3[] For(string name)
    {
        Vector3[] spots;
        if (name.StartsWith("TrollCave", StringComparison.Ordinal))
        {
            spots = TrollCaves;
        }
        else if (name.StartsWith("Crypt", StringComparison.Ordinal))
        {
            spots = Crypts;
        }
        else if (name.StartsWith("MountainCave", StringComparison.Ordinal))
        {
            spots = MountainCaves;
        }
        else
        {
            spots = Array.Empty<Vector3>();
        }

        ModLog.Verbose($"CaveSpots.For: {name}, returns {spots.Length} places");
        return spots;
    }
}
