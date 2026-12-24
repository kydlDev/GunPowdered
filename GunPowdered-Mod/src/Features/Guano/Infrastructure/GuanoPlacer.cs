// GuanoPlacer.cs - Rolls and places Bat Guano deposits in one cave (D-016): GuanoDepositRules decides how ...

using System.Collections.Generic;
using System.Linq;
using GunPowdered.Core;
using GunPowdered.Features.Guano.Domain;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Guano.Infrastructure;

/// <summary>
///     Rolls and places Bat Guano deposits in one cave (D-016): GuanoDepositRules decides how many deposits the cave
///     gets and how many guano each gives, this class puts them on the floor at spots the caller found inside the cave.
///     The roll is seeded by the cave's own seed, so the same cave always rolls the same way.
/// </summary>
internal static class GuanoPlacer
{
    /// <summary>
    ///     Expected outcome: the number of deposits that ended up in the world (0 when the roll gave none or no spot
    ///     had a floor).
    /// </summary>
    internal static int Place(CaveKind kind, IList<Vector3> spots, int seed)
    {
        int placeResult = Place(kind, spots, seed, out _);
        if (RuleLog.Take("GuanoPlacer.Place:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("GuanoPlacer.Place:1", RuleLog.StatusSeconds,
                $"GuanoPlacer.Place: returns {RuleLog.Shown(placeResult)}");
        }

        return placeResult;
    }

    /// <summary>
    ///     Same, and says how many deposits the roll asked for (a planned deposit that found no floor is the
    ///     difference).
    /// </summary>
    internal static int Place(CaveKind kind, IList<Vector3> spots, int seed, out int planned)
    {
        var rng = new SeededRandom(seed ^ 0x6A09E667);
        int[] plan = GuanoDepositRules.Plan(kind, () => rng.NextDouble());
        planned = plan.Length;
        int placed = 0, noFloor = 0;
        if (plan.Length > 0 && spots.Count > 0)
        {
            // every spot, dealt evenly over the cave's floors (D-151: lowest floor first, one per floor per round,
            // random within a floor); a spot without a floor under it (a wall piece, a gap) is skipped and the next one
            // is tried (seen in game: 2 of 3 missed)
            var heights = spots.Select(p => (double)p.y).ToList();
            int[] order = GuanoSpreadRules.FloorOrder(heights, () => rng.NextDouble()).ToArray();
            for (int s = 0; s < order.Length && placed < plan.Length; s++)
            {
                bool floored = DepositSpawner.Floor(spots[order[s]], out Vector3 floor);
                noFloor += floored ? 0 : 1;
                bool stands = floored && DepositSpawner.Spawn(GunPowderedPrefabs.GuanoDeposit, floor, plan[placed],
                    seed + placed) != null;
                placed += stands ? 1 : 0;
            }
        }

        ModLog.Verbose($"GuanoPlacer.Place: {kind}, {spots.Count} spots, planned {planned}, no floor at {noFloor}, " +
                       $"returns {placed}");
        return placed;
    }
}
