// ItemListingTestHooks.cs - TestLab hooks that read the real game: the recipe of an item (ObjectDB) and the mod's ...

// kydl:read-only-observer - test-only: reads the recipe the game really has and what KydlCore's KY-Items registry lists

using System.Globalization;
using System.Text;
using GunPowdered.Core;
using GunPowdered.Integrations.KyRegistry;
using KydlCore.Common;
using KydlCore.Features.Items.Contracts;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     TestLab hooks that read the real game: the recipe of an item (ObjectDB) and the mod's entries in the KY-Items
///     registry (the item viewer's list).
/// </summary>
internal static class ItemListingTestHooks
{
    /// The game's recipe for a prefab: "piece_workbench level 3, makes 5: GP_Gunpowder x3, Obsidian x2, ..." or why
    /// there is none.
    [TestHook("GunPowdered.recipeOf")]
    private static string RecipeOf(string prefab)
    {
        if (ObjectDB.instance == null)
        {
            if (RuleLog.Due("ItemListingTestHooks.RecipeOf:19", RuleLog.StatusSeconds))
            {
                ModLog.Every("ItemListingTestHooks.RecipeOf:19", RuleLog.StatusSeconds,
                    "ItemListingTestHooks.RecipeOf: returns \"no ObjectDB\" because ObjectDB.instance == null (line " +
                        "19)");
            }

            return "no ObjectDB";
        }

        foreach (Recipe r in ObjectDB.instance.m_recipes)
        {
            if (r == null || r.m_item == null || r.m_item.name != prefab)
            {
                if (RuleLog.Due("ItemListingTestHooks.RecipeOf:22", RuleLog.StatusSeconds))
                {
                    ModLog.Every("ItemListingTestHooks.RecipeOf:22", RuleLog.StatusSeconds,
                        "ItemListingTestHooks.RecipeOf: skips to the next item (continue) because r == null || " +
                            "r.m_item == null || r.m_item.name != prefab (line 22)");
                }

                continue;
            }

            string shown = Describe(r);
            ModLog.Verbose("ItemListingTestHooks: recipe of " + prefab + " = " + shown);
            return shown;
        }

        string recipeOfResult = "no recipe for " + prefab;
        if (RuleLog.Due("ItemListingTestHooks.RecipeOf:30", RuleLog.StatusSeconds))
        {
            ModLog.Every("ItemListingTestHooks.RecipeOf:30", RuleLog.StatusSeconds,
                $"ItemListingTestHooks.RecipeOf: returns {recipeOfResult} (line 30)");
        }

        return recipeOfResult;
    }

    private static string Describe(Recipe r)
    {
        var sb = new StringBuilder();
        sb.Append(r.m_craftingStation != null ? r.m_craftingStation.name : "no station").Append(" level ")
            .Append(r.m_minStationLevel.ToString(CultureInfo.InvariantCulture));
        sb.Append(", makes ").Append(r.m_amount.ToString(CultureInfo.InvariantCulture)).Append(", enabled ")
            .Append(r.m_enabled).Append(':');
        for (int i = 0; i < r.m_resources.Length; i++)
        {
            sb.Append(i == 0 ? " " : ", ").Append(r.m_resources[i].m_resItem.name).Append(" x")
                .Append(r.m_resources[i].m_amount.ToString(CultureInfo.InvariantCulture));
        }

        ModLog.Verbose("ItemListingTestHooks.Describe: returns " + sb);
        return sb.ToString();
    }

    /// The game's build piece of a prefab: "category Misc, station piece_workbench: Wood x10, Resin x4, in KY-Items
    /// True" or why there is none.
    [TestHook("GunPowdered.pieceOf")]
    private static string PieceOf(string prefab)
    {
        GameObject go = KyPrefabs.Get(prefab);
        Piece p = TestFind.On<Piece>(go);
        if (p == null)
        {
            string pieceOfResult = "no piece " + prefab;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ItemListingTestHooks.PieceOf: returns {pieceOfResult} because p == null (line 39)");
            }

            return pieceOfResult;
        }

        var sb = new StringBuilder();
        sb.Append("category ").Append(p.m_category == KyItems.Category ? KyCategory.Name : p.m_category.ToString())
            .Append(", station ").Append(p.m_craftingStation != null ? p.m_craftingStation.name : "none")
            .Append(", enabled ").Append(p.m_enabled).Append(':');
        for (int i = 0; i < p.m_resources.Length; i++)
        {
            sb.Append(i == 0 ? " " : ", ").Append(p.m_resources[i].m_resItem.name).Append(" x")
                .Append(p.m_resources[i].m_amount.ToString(CultureInfo.InvariantCulture));
        }

        sb.Append(", in KY-Items ").Append(KyItemsContributions.IsListed(prefab));
        ModLog.Verbose("ItemListingTestHooks: piece " + prefab + " = " + sb);
        return sb.ToString();
    }

    /// The item data of a prefab: "stack 1, weight 20, type Material" (what the inventory enforces).
    [TestHook("GunPowdered.itemOf")]
    private static string ItemOf(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ItemListingTestHooks.ItemOf(prefab={prefab})");
        }

        GameObject go = KyPrefabs.Get(prefab);
        ItemDrop drop = TestFind.On<ItemDrop>(go);
        if (drop == null)
        {
            string itemOfResult = "no item " + prefab;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ItemListingTestHooks.ItemOf: returns {itemOfResult} because drop == null (line 55)");
            }

            return itemOfResult;
        }

        ItemDrop.ItemData.SharedData s = drop.m_itemData.m_shared;
        string itemOfValue = "stack " + s.m_maxStackSize.ToString(CultureInfo.InvariantCulture) + ", weight " +
                             s.m_weight.ToString("0.##", CultureInfo.InvariantCulture) + ", type " + s.m_itemType;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ItemListingTestHooks.ItemOf: returns {itemOfValue} (line 57)");
        }

        return itemOfValue;
    }

    /// "all N listed" when KY-Items lists every item and piece of the mod, else "M of N listed".
    [TestHook("GunPowdered.kyItemsListed")]
    private static string KyItemsListed()
    {
        int listed = KyItemsContributions.ListedCount(), wanted = KyItemsContributions.WantedCount();
        ModLog.Verbose("ItemListingTestHooks: KY-Items lists " + listed + " of " + wanted);
        return listed == wanted ? "all " + wanted + " listed" : listed + " of " + wanted + " listed";
    }

    /// "all N materials" when every ingredient and deposit of the mod is in KY-Items as a Material (the viewer's
    /// Materials tab), else "listed/wanted".
    [TestHook("GunPowdered.kyMaterialsListed")]
    private static string KyMaterialsListed()
    {
        string r = KyItemsContributions.MaterialsListed();
        string[] parts = r.Split('/');
        ModLog.Verbose("ItemListingTestHooks: KY-Items holds " + r + " materials");
        return parts[0] == parts[1] ? "all " + parts[1] + " materials" : r + " materials";
    }
}
