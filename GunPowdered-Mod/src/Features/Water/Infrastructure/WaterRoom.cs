// WaterRoom.cs - how much water still fits into an inventory

using System;
using System.Globalization;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Water.Domain;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GunPowdered.Features.Water.Infrastructure;

/// <summary>
///     Counts the water that fits into an inventory. Expected outcome: between 0 and the most one use takes.
/// </summary>
internal static class WaterRoom
{
    internal const int
        // sanity cap; the player takes ALL the water that fits in the inventory in one go (user, 2026-11-18)
        MaxTake = 1000;

    internal static int FreeRoom(Inventory inv)
    {
        if (RuleLog.Due("WaterRoom.FreeRoom", RuleLog.StatusSeconds))
        {
            ModLog.Every("WaterRoom.FreeRoom", RuleLog.StatusSeconds,
                $"WaterRoom.FreeRoom(inv={RuleLog.Shown(inv)})");
        }

        GameObject water = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(GunPowderedPrefabs.Water) : null;
        if (inv == null || water == null)
        {
            if (RuleLog.Due("WaterRoom.FreeRoom:130", RuleLog.StatusSeconds))
            {
                ModLog.Every("WaterRoom.FreeRoom:130", RuleLog.StatusSeconds,
                    $"WaterRoom.FreeRoom: returns 0 because inv == null || water == null (line 130) - " +
                        $"inv={RuleLog.Shown(inv)}, water={RuleLog.Shown(water)}");
            }

            return 0;
        }

        for (int n = Mathf.Min(MaxTake, Mathf.FloorToInt(ModSettings.RainBarrelCapacity.Value)); n > 0; n--)
        {
            if (inv.CanAddItem(water, n))
            {
                int freeRoom = n;
                if (RuleLog.Due("WaterRoom.FreeRoom:131", RuleLog.StatusSeconds))
                {
                    ModLog.Every("WaterRoom.FreeRoom:131", RuleLog.StatusSeconds,
                        $"WaterRoom.FreeRoom: returns {freeRoom} because inv.CanAddItem(water, n) (line 131)");
                }

                return freeRoom;
            }
        }

        if (RuleLog.Due("WaterRoom.FreeRoom:132", RuleLog.StatusSeconds))
        {
            ModLog.Every("WaterRoom.FreeRoom:132", RuleLog.StatusSeconds,
                $"WaterRoom.FreeRoom: returns 0 (line 132) - inv={RuleLog.Shown(inv)}");
        }

        return 0;
    }

    /// <summary>Puts water into the inventory, stack by stack. Expected outcome: false when there is nothing to
    /// add.</summary>
    internal static bool Add(Inventory inv, int amount)
    {
        GameObject water = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(GunPowderedPrefabs.Water) : null;
        bool add = water != null && amount > 0;
        for (int left = add ? amount : 0; left > 0; left -= ItemCatalog.Water.Stack)
        {
            inv.AddItem(water, Mathf.Min(left, ItemCatalog.Water.Stack));
        }

        ModLog.Verbose($"WaterRoom.Add: {amount}, returns {add}");
        return add;
    }
}
