// CannonInventory.cs - The items the Hand Cannon takes from and gives back to an inventory, found by prefab ...

using System.Linq;
using GunPowdered.Features.Cannon.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     The items the Hand Cannon takes from and gives back to an inventory, found by prefab name (the shown names are
///     localised).
/// </summary>
internal static class CannonInventory
{
    private const float DropDistance = 0.6f;

    /// <summary>
    ///     How many items of the prefab the inventory holds (all stacks). Expected outcome: 0 for a null inventory.
    /// </summary>
    internal static int Count(Inventory inv, string prefab)
    {
        if (RuleLog.Take("CannonInventory.Count", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonInventory.Count", RuleLog.StatusSeconds,
                $"CannonInventory.Count(inv={RuleLog.Shown(inv)}, prefab={RuleLog.Shown(prefab)})");
        }

        if (inv == null)
        {
            if (RuleLog.Take("CannonInventory.Count:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonInventory.Count:1", RuleLog.StatusSeconds,
                    $"CannonInventory.Count: returns 0 because inv == null - inv={RuleLog.Shown(inv)}, " +
                    $"prefab={RuleLog.Shown(prefab)}");
            }

            return 0;
        }

        int n = 0;
        foreach (ItemDrop.ItemData i in inv.GetAllItems())
        {
            if (Is(i, prefab))
            {
                n += i.m_stack;
            }
        }

        int count = n;
        if (RuleLog.Take("CannonInventory.Count:17", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonInventory.Count:17", RuleLog.StatusSeconds,
                $"CannonInventory.Count: returns {count} (line 17)");
        }

        return count;
    }

    /// <summary>
    ///     How many of each cannon ball (CannonAmmoRules.Balls, in that order) the inventory holds (D-145).
    /// </summary>
    internal static int[] BallsCarried(Inventory inv)
    {
        if (RuleLog.Take("CannonInventory.BallsCarried", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonInventory.BallsCarried", RuleLog.StatusSeconds,
                $"CannonInventory.BallsCarried(inv={RuleLog.Shown(inv)})");
        }

        string[] balls = CannonAmmoRules.Balls;
        int[] counts = new int[balls.Length];
        for (int i = 0; i < balls.Length; i++)
        {
            counts[i] = Count(inv, balls[i]);
        }

        int[] ballsCarried = counts;
        if (RuleLog.Take("CannonInventory.BallsCarried:27", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonInventory.BallsCarried:27", RuleLog.StatusSeconds,
                $"CannonInventory.BallsCarried: returns {ballsCarried} (line 27)");
        }

        return ballsCarried;
    }

    /// <summary>
    ///     Takes amount items of the prefab out of the inventory. Expected outcome: true when all of them were taken
    ///     (nothing is taken when too few).
    /// </summary>
    internal static bool Take(Inventory inv, string prefab, int amount)
    {
        bool enough = amount <= 0 || Count(inv, prefab) >= amount;
        int left = enough ? amount : 0;
        ItemDrop.ItemData[] stacks = left > 0
            ? inv.GetAllItems().Where(i => Is(i, prefab)).ToArray()
            : new ItemDrop.ItemData[0];
        foreach (ItemDrop.ItemData i in stacks)
        {
            int take = Mathf.Min(left, i.m_stack);
            if (take > 0)
            {
                inv.RemoveItem(i, take);
                left -= take;
            }
        }

        bool taken = enough && left <= 0;
        if (RuleLog.Take("CannonInventory.Take", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonInventory.Take", RuleLog.StatusSeconds,
                $"CannonInventory.Take: {amount} {prefab}, enough {enough}, returns {taken}");
        }

        return taken;
    }

    /// <summary>
    ///     Gives amount items of the prefab to the player; what does not fit is dropped at their feet. Expected
    ///     outcome: the number that went into the inventory (the rest lies on the ground).
    /// </summary>
    internal static int Give(Player p, string prefab, int amount)
    {
        GameObject go = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        if (p == null || go == null || amount <= 0)
        {
            if (RuleLog.Take("CannonInventory.Give:55", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonInventory.Give:55", RuleLog.StatusSeconds,
                    $"CannonInventory.Give: returns 0 because p == null || go == null || amount <= 0 (line 55) - " +
                    $"p={RuleLog.Shown(p)}, prefab={RuleLog.Shown(prefab)}, amount={RuleLog.Shown(amount)}, " +
                    $"go={RuleLog.Shown(go)}");
            }

            return 0;
        }

        int added = 0;
        for (int k = 0; k < amount; k++)
        {
            if (p.GetInventory().AddItem(go, 1))
            {
                added++;
            }
            else
            {
                Drop(prefab, 1, p.transform.position + p.transform.forward * DropDistance + Vector3.up);
            }
        }

        if (added < amount)
        {
            ModLog.Verbose("CannonInventory: " + (amount - added) + " " + prefab + " did not fit, dropped");
        }

        int give = added;
        if (RuleLog.Take("CannonInventory.Give:63", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonInventory.Give:63", RuleLog.StatusSeconds,
                $"CannonInventory.Give: returns {give} (line 63)");
        }

        return give;
    }

    /// <summary>
    ///     Drops amount items of the prefab into the world at the position. Expected outcome: the number dropped.
    /// </summary>
    internal static int Drop(string prefab, int amount, Vector3 at)
    {
        if (RuleLog.Take("CannonInventory.Drop", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonInventory.Drop", RuleLog.StatusSeconds,
                $"CannonInventory.Drop(prefab={RuleLog.Shown(prefab)}, amount={RuleLog.Shown(amount)}, " +
                $"at={RuleLog.Shown(at)})");
        }

        GameObject go = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        if (go == null)
        {
            if (RuleLog.Take("CannonInventory.Drop:71", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonInventory.Drop:71", RuleLog.StatusSeconds,
                    $"CannonInventory.Drop: returns 0 because go == null (line 71) - prefab={RuleLog.Shown(prefab)}, " +
                    $"amount={RuleLog.Shown(amount)}, at={RuleLog.Shown(at)}, go={RuleLog.Shown(go)}");
            }

            return 0;
        }

        for (int k = 0; k < amount; k++)
        {
            GameObject drop = Object.Instantiate(go, at + Vector3.up * (0.15f * k),
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            ItemDrop item = drop.GetComponent<ItemDrop>();
            if (item != null)
            {
                ItemDrop.OnCreateNew(item);
            }
        }

        int dropResult = amount;
        if (RuleLog.Take("CannonInventory.Drop:78", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonInventory.Drop:78", RuleLog.StatusSeconds,
                $"CannonInventory.Drop: returns {dropResult} (line 78)");
        }

        return dropResult;
    }

    /// <summary>Does the player hold a torch (a Torch type item equipped in either hand)?</summary>
    internal static bool HoldsTorch(Player p)
    {
        if (RuleLog.Take("CannonInventory.HoldsTorch", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonInventory.HoldsTorch", RuleLog.StatusSeconds,
                $"CannonInventory.HoldsTorch(p={RuleLog.Shown(p)})");
        }

        if (p == null)
        {
            if (RuleLog.Take("CannonInventory.HoldsTorch:3", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonInventory.HoldsTorch:3", RuleLog.StatusSeconds,
                    $"CannonInventory.HoldsTorch: returns false because p == null - p={RuleLog.Shown(p)}");
            }

            return false;
        }

        foreach (ItemDrop.ItemData i in p.GetInventory().GetAllItems())
        {
            if (i.m_equipped && i.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch)
            {
                if (RuleLog.Take("CannonInventory.HoldsTorch:87", RuleLog.StatusSeconds))
                {
                    ModLog.Every("CannonInventory.HoldsTorch:87", RuleLog.StatusSeconds,
                        "CannonInventory.HoldsTorch: returns true because i.m_equipped && i.m_shared.m_itemType == " +
                        "ItemDrop.ItemData.ItemType.Torch (line 87)");
                }

                return true;
            }
        }

        if (RuleLog.Take("CannonInventory.HoldsTorch:88", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonInventory.HoldsTorch:88", RuleLog.StatusSeconds,
                $"CannonInventory.HoldsTorch: returns false (line 88) - p={RuleLog.Shown(p)}");
        }

        return false;
    }

    private static bool Is(ItemDrop.ItemData i, string prefab)
    {
        bool isResult = i != null && i.m_dropPrefab != null && i.m_dropPrefab.name == prefab;
        if (RuleLog.Take("CannonInventory.Is:4", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonInventory.Is:4", RuleLog.StatusSeconds,
                $"CannonInventory.Is: returns {RuleLog.Shown(isResult)}");
        }

        return isResult;
    }
}
