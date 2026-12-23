// ItemMaker.cs - makes one item of the catalog from a vanilla prefab

using System;
using System.Collections.Generic;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Infrastructure;
using GunPowdered.Features.Dynamite.Infrastructure;
using GunPowdered.Features.ExplosiveArrows.Infrastructure;
using GunPowdered.Features.Grenades.Infrastructure;
using GunPowdered.Features.Musket.Infrastructure;
using GunPowdered.Integrations.KyRegistry;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.Items;

/// <summary>Clones, names and sets up an item (material, tool or weapon) and gives it to KY-Items.</summary>
internal static class ItemMaker
{
    /// <summary>What an item needs beyond its name, look and numbers.</summary>
    private static readonly Dictionary<string, Action<GameObject>> SetUps = new()
    {
        { GunPowderedPrefabs.SpikedGrenade, prefab => GrenadeSetup.Configure(prefab) },
        { GunPowderedPrefabs.CannonBall, prefab => CannonSetup.ConfigureBall(prefab) },
        { GunPowderedPrefabs.FlametalCannonBall, prefab => CannonSetup.ConfigureBall(prefab) },
        { GunPowderedPrefabs.Musket, prefab => MusketSetup.Configure(prefab) },
        { GunPowderedPrefabs.Dynamite, prefab => DynamiteSetup.Configure(prefab) },
        { GunPowderedPrefabs.DeepNorthPack, prefab => DynamiteSetup.ConfigurePack(prefab) },
        { GunPowderedPrefabs.ExplosiveArrow, prefab => ExplosiveArrowSetup.Configure(prefab) }
    };

    /// <summary>Expected outcome: true when the prefab could be cloned and set up.</summary>
    internal static bool Make(ItemSpec s)
    {
        GameObject prefab = KyPrefabs.Clone(s.Id, s.CloneOf);
        ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
        if (drop == null)
        {
            ModLog.Warn("ItemMaker: item " + s.Id + " not made - could not clone " + s.CloneOf + " (prefab " +
                        (prefab != null) + ")");
        }
        else
        {
            // findable by name for the set-up below (an ingredient, a projectile) before KyItems puts it into the game
            KyPrefabs.Add(prefab);
            Describe(s, drop, prefab);
            if (SetUps.TryGetValue(s.Id, out Action<GameObject> setUp))
            {
                setUp(prefab);
            }

            ItemGroundModel.AddIfBoth(prefab); // T-017 / T-019: an item with a hand copy is drawn once on the ground
            if (!KyItemsContributions.Contribute(s, prefab, true))
            {
                ModLog.Warn("ItemMaker: KY-Items refused item " + s.Id);
            }
        }

        ModLog.Verbose($"ItemMaker.Make: item {s.Id} from {s.CloneOf}, stack {s.Stack}, recipe {s.HasRecipe} at " +
                       $"station level {s.StationLevel}, returns {drop != null}");
        return drop != null;
    }

    private static void Describe(ItemSpec s, ItemDrop drop, GameObject prefab)
    {
        ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
        shared.m_name = s.Name;
        shared.m_description = s.Description;
        shared.m_weight = s.Weight;
        shared.m_maxStackSize = s.Stack;
        drop.m_itemData.m_dropPrefab = prefab;
        BundleVisuals.Apply(s.Id, prefab);
        Sprite icon = BundleVisuals.Icon(s.Id);
        if (icon != null)
        {
            shared.m_icons = new[] { icon };
        }

        ModLog.Verbose($"ItemMaker.Describe: {s.Id}, own icon {icon != null}");
    }
}
