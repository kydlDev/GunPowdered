// BucketUse.cs - What happens when the player uses a Bucket (D-008): hold the empty bucket, face water, ...

using System;
using System.Collections;
using System.Globalization;
using System.Text;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Water.Infrastructure;

/// <summary>
///     What happens when the player uses a Bucket (D-008): hold the empty bucket, face water, use it. The bucket turns
///     into the full bucket (visible), and after a short moment the water lands in the inventory and the bucket is
///     empty again. Runs on the player's own client; the items are the player's, so no other client is involved.
/// </summary>
internal static class BucketUse
{
    private const float SearchStep = 0.75f;
    private const float WaterDepth = 0.1f;

    private const float ReachMetres = 2.5f;
    private static bool _busy;

    /// <summary>The name of the prefab an item was made from ("" when unknown).</summary>
    internal static string PrefabOf(ItemDrop.ItemData item)
    {
        if (RuleLog.Take("BucketUse.PrefabOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("BucketUse.PrefabOf", RuleLog.StatusSeconds,
                $"BucketUse.PrefabOf(item={RuleLog.Shown(item)})");
        }

        return item != null && item.m_dropPrefab != null ? item.m_dropPrefab.name : "";
    }

    /// <summary>
    ///     Handles one use of the held item. Expected outcome: true when the held item is one of the buckets (the use
    ///     was handled here and the normal attack must not run).
    /// </summary>
    internal static bool Use(Player player, ItemDrop.ItemData held)
    {
        if (RuleLog.Take("BucketUse.Use", RuleLog.StatusSeconds))
        {
            ModLog.Every("BucketUse.Use", RuleLog.StatusSeconds,
                $"BucketUse.Use(player={RuleLog.Shown(player)}, held={RuleLog.Shown(held)})");
        }

        string prefab = PrefabOf(held);
        bool isEmpty = prefab == GunPowderedPrefabs.Bucket, isFull = prefab == GunPowderedPrefabs.BucketFull;
        if (!isEmpty && !isFull)
        {
            if (RuleLog.Take("BucketUse.Use:37", RuleLog.StatusSeconds))
            {
                ModLog.Every("BucketUse.Use:37", RuleLog.StatusSeconds,
                    $"BucketUse.Use: returns false because !isEmpty && !isFull (line 37) - " +
                        $"player={RuleLog.Shown(player)}, held={RuleLog.Shown(held)}, " +
                        $"isEmpty={RuleLog.Shown(isEmpty)}, isFull={RuleLog.Shown(isFull)}");
            }

            return false;
        }

        if (!ModSettings.FeatureOn(ModSettings.EnableWater))
        {
            player.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_water_off"));
            if (RuleLog.Take("BucketUse.Use:38", RuleLog.StatusSeconds))
            {
                ModLog.Every("BucketUse.Use:38", RuleLog.StatusSeconds,
                    $"BucketUse.Use: returns true because !ModSettings.FeatureOn(ModSettings.EnableWater) (line 38) " +
                        $"- player={RuleLog.Shown(player)}, held={RuleLog.Shown(held)}");
            }

            return true;
        }

        if (_busy)
        {
            if (RuleLog.Take("BucketUse.Use:39", RuleLog.StatusSeconds))
            {
                ModLog.Every("BucketUse.Use:39", RuleLog.StatusSeconds,
                    $"BucketUse.Use: returns true because _busy (line 39) - player={RuleLog.Shown(player)}, " +
                        $"held={RuleLog.Shown(held)}, _busy={RuleLog.Shown(_busy)}");
            }

            return true;
        }

        PourOrFill(player, held, isFull);

        if (RuleLog.Take("BucketUse.Use:44", RuleLog.StatusSeconds))
        {
            ModLog.Every("BucketUse.Use:44", RuleLog.StatusSeconds,
                $"BucketUse.Use: returns true (line 44) - player={RuleLog.Shown(player)}, held={RuleLog.Shown(held)}");
        }

        return true;
    }

    private static void PourOrFill(Player player, ItemDrop.ItemData held, bool isFull)
    {
        if (isFull)
        {
            Plugin.Instance.StartCoroutine(PourRoutine(player, held));
        }
        else if (WaterAhead(player))
        {
            Plugin.Instance.StartCoroutine(FillThenPour(player, held));
        }
        else
        {
            player.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_face_water"));
        }
        ModLog.Verbose($"BucketUse.PourOrFill: {player.GetPlayerName()}, full bucket {isFull}");
    }

    // water within reach in front of the player: the surface lies above the ground there. The surface is the local
    // water volume's level, or the world's sea level (lakes, rivers and the sea all lie at it): at a lake shore the
    // volume lookup alone found nothing (run core3)
    private static bool WaterAhead(Player p)
    {
        float sea = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : float.MinValue;
        var probes = new StringBuilder();
        for (float d = 1f; d <= ReachMetres; d += SearchStep)
        {
            Vector3 point = p.transform.position + p.transform.forward * d;
            float surface = Mathf.Max(Floating.GetLiquidLevel(point, 1f, LiquidType.Water), sea);
            float ground = ZoneSystem.instance != null ? ZoneSystem.instance.GetGroundHeight(point) : point.y;
            probes.Append(d.ToString("0.0")).Append(" m: surface ").Append(surface.ToString("0.0")).Append(" ground ")
                .Append(ground.ToString("0.0")).Append("; ");
            if (surface > ground + WaterDepth)
            {
                ModLog.Decision("bucket water check", "water ahead",
                    "player at " + p.transform.position.ToString("0.0") + ", " + probes);
                return surface > ground;
            }
        }

        ModLog.Decision("bucket water check", "no water ahead",
            "player at " + p.transform.position.ToString("0.0") + ", facing " + p.transform.forward.ToString("0.0") +
            ", sea level " + sea + ", " + probes);
        return sea < float.MinValue;
    }

    private static IEnumerator FillThenPour(Player p, ItemDrop.ItemData item)
    {
        _busy = true;
        bool turned = Turn(p, item, GunPowderedPrefabs.BucketFull);
        ModLog.State("bucket", "empty", turned ? "full" : "fill failed", "used facing water");
        if (turned)
        {
            yield return new WaitForSeconds(ModSettings.BucketFillSeconds.Value);
            Pour(p, item);
        }

        _busy = false;
    }

    private static IEnumerator PourRoutine(Player p, ItemDrop.ItemData item)
    {
        if (RuleLog.Take("BucketUse.PourRoutine", RuleLog.StatusSeconds))
        {
            ModLog.Every("BucketUse.PourRoutine", RuleLog.StatusSeconds,
                $"BucketUse.PourRoutine(p={RuleLog.Shown(p)}, item={RuleLog.Shown(item)})");
        }

        _busy = true;
        Pour(p, item);
        _busy = false;
        if (RuleLog.Take("BucketUse.PourRoutine:88", RuleLog.StatusSeconds))
        {
            ModLog.Every("BucketUse.PourRoutine:88", RuleLog.StatusSeconds,
                $"BucketUse.PourRoutine: stops (yield break) (line 88) - p={RuleLog.Shown(p)}, " +
                    $"item={RuleLog.Shown(item)}");
        }

        yield break;
    }

    // full bucket -> Water into the inventory, bucket back to empty (stays full when the inventory has no room)
    private static void Pour(Player p, ItemDrop.ItemData item)
    {
        try
        {
            GameObject water = ZNetScene.instance != null
                ? ZNetScene.instance.GetPrefab(GunPowderedPrefabs.Water)
                : null;
            int amount = ModSettings.WaterPerBucket.Value;
            if (water == null || !p.GetInventory().CanAddItem(water, amount))
            {
                p.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_inventory_full"));
                if (RuleLog.Take("BucketUse.Pour:101", RuleLog.StatusSeconds))
                {
                    ModLog.Every("BucketUse.Pour:101", RuleLog.StatusSeconds,
                        $"BucketUse.Pour: returns (line 101) - p={RuleLog.Shown(p)}, item={RuleLog.Shown(item)}");
                }

                return;
            }

            p.GetInventory().AddItem(water, amount);
            bool emptied = Turn(p, item, GunPowderedPrefabs.Bucket);
            p.Message(MessageHud.MessageType.TopLeft,
                Loc.T("gunpowdered_msg_took_water", amount.ToString(CultureInfo.InvariantCulture)));
            ModLog.State("bucket", "full", emptied ? "empty" : "empty failed",
                amount + " Water added to the inventory");
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("BucketUse.Pour: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("BucketUse.Pour: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
    }

    // The same inventory item becomes the other bucket (so it keeps its slot) and is held again so the hand model
    // follows.
    private static bool Turn(Player p, ItemDrop.ItemData item, string toPrefab)
    {
        if (RuleLog.Take("BucketUse.Turn", RuleLog.StatusSeconds))
        {
            ModLog.Every("BucketUse.Turn", RuleLog.StatusSeconds,
                $"BucketUse.Turn(p={RuleLog.Shown(p)}, item={RuleLog.Shown(item)}, " +
                    $"toPrefab={RuleLog.Shown(toPrefab)})");
        }

        GameObject to = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(toPrefab) : null;
        ItemDrop drop = to != null ? to.GetComponent<ItemDrop>() : null;
        if (drop == null)
        {
            if (RuleLog.Take("BucketUse.Turn:128", RuleLog.StatusSeconds))
            {
                ModLog.Every("BucketUse.Turn:128", RuleLog.StatusSeconds,
                    $"BucketUse.Turn: returns false because drop == null (line 128) - p={RuleLog.Shown(p)}, " +
                        $"item={RuleLog.Shown(item)}, toPrefab={RuleLog.Shown(toPrefab)}, drop={RuleLog.Shown(drop)}");
            }

            return false;
        }

        bool wasHeld = item.m_equipped;
        if (wasHeld)
        {
            p.UnequipItem(item, false);
        }

        item.m_dropPrefab = to;
        item.m_shared = drop.m_itemData.m_shared;
        if (wasHeld)
        {
            p.EquipItem(item, false);
        }

        bool turn = PrefabOf(item) == toPrefab;
        if (RuleLog.Take("BucketUse.Turn:134", RuleLog.StatusSeconds))
        {
            ModLog.Every("BucketUse.Turn:134", RuleLog.StatusSeconds, $"BucketUse.Turn: returns {turn} (line 134)");
        }

        return turn;
    }
}
