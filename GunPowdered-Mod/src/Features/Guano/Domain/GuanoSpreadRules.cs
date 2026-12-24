// GuanoSpreadRules.cs - D-151 (user 2026-11-21 12:25): the deposits of a cave are "distributed evenly per ...

using System;
using System.Collections.Generic;
using System.Linq;
using GunPowdered.Core;

namespace GunPowdered.Features.Guano.Domain;

/// <summary>
///     D-151 (user 2026-11-21 12:25): the deposits of a cave are "distributed evenly per floors of a cave". The cave's
///     candidate spots are grouped into floors by their height (a new floor starts where the next spot is more than
///     <see cref="FloorGap" /> m above the one below), each floor's spots are shuffled, and the spots are dealt
///     round-robin from the lowest floor up: one per floor, then a second per floor, and so on. The placer takes them
///     in this order (skipping a spot without ground), so N deposits land on the floors as evenly as N allows. Pure:
///     the caller hands in [0, 1) numbers.
/// </summary>
internal static class GuanoSpreadRules
{
    /// <summary>
    ///     Height step (m) that starts a new floor: Valheim's cave levels lie about 8-12 m apart, a room's own floor
    ///     varies by a few metres.
    /// </summary>
    internal const double FloorGap = 5.0;

    /// <summary>
    ///     The order to try the spots in. Expected outcome: every index of <paramref name="heights" /> exactly once;
    ///     the first k indices hold spots of min(k, floors) different floors; an empty input gives an empty order.
    /// </summary>
    internal static int[] FloorOrder(IList<double> heights, Func<double> next01)
    {
        List<List<int>> floors = Floors(heights);
        floors.ForEach(floor => Shuffle(floor, next01));
        int rounds = floors.Count > 0 ? floors.Max(floor => floor.Count) : 0;
        int[] order = Enumerable.Range(0, rounds)
            .SelectMany(round => floors.Where(floor => round < floor.Count).Select(floor => floor[round])).ToArray();
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"GuanoSpreadRules.FloorOrder: {floors.Count} floor(s), returns {order.Length} index(es)");
        }

        return order;
    }

    /// <summary>
    ///     The spots grouped into floors, lowest first. Expected outcome: every index in exactly one floor; floors
    ///     ordered by height.
    /// </summary>
    internal static List<List<int>> Floors(IList<double> heights)
    {
        var floors = new List<List<int>>();
        int count = heights == null ? 0 : heights.Count;
        double previous = double.NegativeInfinity;
        foreach (int i in Enumerable.Range(0, count).OrderBy(i => heights[i]).ThenBy(i => i))
        {
            if (floors.Count == 0 || heights[i] - previous > FloorGap)
            {
                floors.Add(new List<int>());
            }

            floors[floors.Count - 1].Add(i);
            previous = heights[i];
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"GuanoSpreadRules.Floors: {count} spot(s), returns {floors.Count} floor(s)");
        }

        return floors;
    }

    private static void Shuffle(List<int> list, Func<double> next01)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"GuanoSpreadRules.Shuffle({list.Count} item(s))");
        }

        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Roll.IntInclusive(0, i, next01());
            int t = list[i];
            list[i] = list[j];
            list[j] = t;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"GuanoSpreadRules.Shuffle: returns - list={RuleLog.Shown(list)}, " +
                            $"next01={RuleLog.Shown(next01)}");
        }
    }
}
