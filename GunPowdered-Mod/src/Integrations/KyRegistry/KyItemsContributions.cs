// KyItemsContributions.cs - GunPowdered's items and pieces in KydlCore's KY-Items registry, which the item viewer ...

using System;
using System.Collections.Generic;
using GunPowdered.Configuration;
using GunPowdered.Bootstrap;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Features.Items.Contracts;
using UnityEngine;

namespace GunPowdered.Integrations.KyRegistry;

/// <summary>
///     GunPowdered's items and pieces in KydlCore's KY-Items registry, which the item viewer lists (user, 2026-11-18:
///     "all items from this mod should be visible in KydlCore's item viewer"). Each catalog entry is contributed as
///     "gunpowdered:&lt;prefab in lowercase&gt;" with its recipe, once the prefabs exist. The mod still adds the items
///     and pieces to the game through KY-Items itself (RegisterInGame = true, ItemRegistry); the deposits are listed
///     only (their mod adds them through KyPrefabs). Ingredients (bat guano, saltpeter, gunpowder, water) and the world
///     deposits are contributed as KyKind.Material, which the viewer shows in its Materials tab (user, 2026-11-18).
///     Items stay listed whatever the Enable switches say: they are always registered in the game (PROJECT_RULES 17).
/// </summary>
internal static class KyItemsContributions
{
    private static readonly HashSet<string> Ingredients = new()
    {
        GunPowderedPrefabs.BatGuano, GunPowderedPrefabs.Saltpeter, GunPowderedPrefabs.Gunpowder,
        GunPowderedPrefabs.Water
    };

    private static bool _hooked;

    internal static string IdOf(string prefab)
    {
        string idOfResult = "gunpowdered:" + prefab.ToLowerInvariant();
        if (RuleLog.Take("KyItemsContributions.IdOf:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.IdOf:1", RuleLog.StatusSeconds,
                $"KyItemsContributions.IdOf: returns {RuleLog.Shown(idOfResult)}");
        }

        return idOfResult;
    }

    /// <summary>
    ///     Lists every catalog entry now and again when the prefabs are in the network scene (KyPrefabs). Expected
    ///     outcome: true when the hook is in place; the entries are listed as soon as their prefabs exist.
    /// </summary>
    internal static bool Start()
    {
        if (!_hooked)
        {
            _hooked = true;
            KyPrefabs.PrefabsRegistered += OnPrefabsRegistered;
        }

        int listed = ContributeAll();
        ModLog.Verbose("KyItemsContributions: started, " + listed + " of " + Wanted().Count +
                       " entries listed (the rest wait for the prefabs)");
        return _hooked;
    }

    /// <summary>How many of the mod's items and pieces KY-Items lists now (test hook). Deposits and ingredients count
    /// too.</summary>
    internal static int ListedCount()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KyItemsContributions.ListedCount - tick {System.Environment.TickCount}");
        }

        int n = 0;
        foreach (ItemSpec s in Wanted())
        {
            if (KyItems.FindById(IdOf(s.Id)) != null)
            {
                n++;
            }
        }

        int listedCount = n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KyItemsContributions.ListedCount: returns {listedCount} (line 45)");
        }

        return listedCount;
    }

    /// <summary>Does KY-Items list this prefab of the mod now (test hook).</summary>
    internal static bool IsListed(string prefab)
    {
        bool isListedResult = KyItems.FindById(IdOf(prefab)) != null;
        if (RuleLog.Take("KyItemsContributions.IsListed:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.IsListed:3", RuleLog.StatusSeconds,
                $"KyItemsContributions.IsListed: returns {RuleLog.Shown(isListedResult)}");
        }

        return isListedResult;
    }

    /// <summary>How many the mod wants listed (every catalog entry: items, pieces, ingredients and deposits).</summary>
    internal static int WantedCount()
    {
        int wantedCountResult = Wanted().Count;
        if (RuleLog.Take("KyItemsContributions.WantedCount:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.WantedCount:5", RuleLog.StatusSeconds,
                $"KyItemsContributions.WantedCount: returns {RuleLog.Shown(wantedCountResult)}");
        }

        return wantedCountResult;
    }

    private static List<ItemSpec> Wanted()
    {
        if (RuleLog.Take("KyItemsContributions.Wanted", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.Wanted", RuleLog.StatusSeconds,
                $"KyItemsContributions.Wanted - tick {System.Environment.TickCount}");
        }

        var list = new List<ItemSpec>();
        foreach (ItemSpec s in ItemCatalog.All)
        {
            list.Add(s);
        }

        List<ItemSpec> wantedResult = list;
        if (RuleLog.Take("KyItemsContributions.Wanted:59", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.Wanted:59", RuleLog.StatusSeconds,
                $"KyItemsContributions.Wanted: returns {wantedResult} (line 59)");
        }

        return wantedResult;
    }

    /// <summary>
    ///     Ingredients (what recipes and stations consume) and gatherables / deposits: the Materials tab of the item
    ///     viewer.
    /// </summary>
    internal static bool IsMaterial(ItemSpec s)
    {
        bool isMaterialResult = s.Kind == ItemKind.Deposit || Ingredients.Contains(s.Id);
        if (RuleLog.Take("KyItemsContributions.IsMaterial:7", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.IsMaterial:7", RuleLog.StatusSeconds,
                $"KyItemsContributions.IsMaterial: returns {RuleLog.Shown(isMaterialResult)}");
        }

        return isMaterialResult;
    }

    /// <summary>"listed/wanted" of the materials KY-Items holds as KyKind.Material (test hook).</summary>
    internal static string MaterialsListed()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KyItemsContributions.MaterialsListed - tick {System.Environment.TickCount}");
        }

        int listed = 0, wanted = 0;
        foreach (ItemSpec s in Wanted())
        {
            if (!IsMaterial(s))
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "KyItemsContributions.MaterialsListed: skips to the next item (continue) because " +
                            "!IsMaterial(s) (line 73)");
                }

                continue;
            }

            wanted++;
            KyEntry e = KyItems.FindById(IdOf(s.Id));
            if (e != null && e.Kind == KyKind.Material)
            {
                listed++;
            }
        }

        string materialsListed = listed + "/" + wanted;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KyItemsContributions.MaterialsListed: returns {materialsListed} (line 78)");
        }

        return materialsListed;
    }

    private static void OnPrefabsRegistered(object sender, EventArgs e)
    {
        ModLog.Verbose("KyItemsContributions: prefabs registered, " + ContributeAll() + " entries listed");
    }

    private static int ContributeAll()
    {
        if (RuleLog.Take("KyItemsContributions.ContributeAll", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.ContributeAll", RuleLog.StatusSeconds,
                $"KyItemsContributions.ContributeAll - tick {System.Environment.TickCount}");
        }

        int listed = 0;
        foreach (ItemSpec s in Wanted())
        {
            if (TryContribute(s))
            {
                listed++;
            }
        }

        int contributeAll = listed;
        if (RuleLog.Take("KyItemsContributions.ContributeAll:88", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.ContributeAll:88", RuleLog.StatusSeconds,
                $"KyItemsContributions.ContributeAll: returns {contributeAll} (line 88)");
        }

        return contributeAll;
    }

    private static bool TryContribute(ItemSpec s)
    {
        string id = IdOf(s.Id);
        if (KyItems.FindById(id) != null)
        {
            if (RuleLog.Take("KyItemsContributions.TryContribute:94", RuleLog.StatusSeconds))
            {
                ModLog.Every("KyItemsContributions.TryContribute:94", RuleLog.StatusSeconds,
                    $"KyItemsContributions.TryContribute: returns true because KyItems.FindById(id) != null (line " +
                        $"94) - s={RuleLog.Shown(s)}, id={RuleLog.Shown(id)}");
            }

            return true;
        }

        GameObject prefab = KyPrefabs.Get(s.Id);
        if (prefab == null)
        {
            if (RuleLog.Take("KyItemsContributions.TryContribute:96", RuleLog.StatusSeconds))
            {
                ModLog.Every("KyItemsContributions.TryContribute:96", RuleLog.StatusSeconds,
                    $"KyItemsContributions.TryContribute: returns false because prefab == null (line 96) - " +
                        $"s={RuleLog.Shown(s)}, prefab={RuleLog.Shown(prefab)}");
            }

            return false;
        }

        bool contribute = Contribute(s, prefab, false);
        if (RuleLog.Take("KyItemsContributions.TryContribute:101", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.TryContribute:101", RuleLog.StatusSeconds,
                $"KyItemsContributions.TryContribute: returns {contribute} (line 101)");
        }

        return contribute;
    }

    /// <summary>
    ///     Gives a finished prefab of the catalog to KydlCore's KY-Items. With <paramref name="registerInGame" />
    ///     KydlCore also puts it into the game (items and their recipes into ObjectDB, pieces into the Hammer's
    ///     KY-Items category); a deposit is no item, its mod adds it to the network scene (KyPrefabs). Expected
    ///     outcome: true when KY-Items accepted it (or knew it already).
    /// </summary>
    internal static bool Contribute(ItemSpec s, GameObject prefab, bool registerInGame)
    {
        string id = IdOf(s.Id);
        if (KyItems.FindById(id) != null)
        {
            if (RuleLog.Take("KyItemsContributions.Contribute:known", RuleLog.StatusSeconds))
            {
                ModLog.Every("KyItemsContributions.Contribute:known", RuleLog.StatusSeconds,
                    $"KyItemsContributions.Contribute: {id} is listed already - returns true");
            }

            return true;
        }

        var contribution = new KyContribution
        {
            Id = id,
            ModGuid = Plugin.ModGuid,
            DisplayName = s.Name,
            Prefab = prefab,
            Kind = KindOf(s),
            Recipe = RecipeOf(s),
            RegisterInGame = registerInGame,
            Tags = TagsOf(s)
        };

        // station, level, amount and ingredients are settings the server's admin decides; the catalog's values are
        // their defaults
        bool recipeBound = registerInGame &&
                           KyRecipeConfig.Bind(Plugin.Instance.Config, ModSync.Sync, contribution, "Recipe - " + s.Id);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KyItemsContributions.Contribute: the recipe of {s.Id} is a setting: {recipeBound}");
        }

        KyResult r = KyItems.Contribute(contribution);
        if (!r.Accepted)
        {
            ModLog.Warn("KyItemsContributions: KY-Items refused " + id + ": " + r.Reason);
        }

        bool contribute = r.Accepted;
        if (RuleLog.Take("KyItemsContributions.Contribute:109", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.Contribute:109", RuleLog.StatusSeconds,
                $"KyItemsContributions.Contribute: returns {contribute} (line 109)");
        }

        return contribute;
    }

    private static KyKind KindOf(ItemSpec s)
    {
        KyKind other = s.Kind == ItemKind.Piece ? KyKind.Piece : KyKind.Item;
        KyKind kind = IsMaterial(s) ? KyKind.Material : other;
        ModLog.Verbose($"KyItemsContributions.KindOf: {s.Id}, returns {kind}");
        return kind;
    }

    private static string[] TagsOf(ItemSpec s)
    {
        var tags = new List<string> { "GunPowdered", s.Kind.ToString() };
        if (IsMaterial(s))
        {
            tags.Add(s.Kind == ItemKind.Deposit ? "deposit" : "ingredient");
        }

        ModLog.Verbose($"KyItemsContributions.TagsOf: {s.Id}, returns {string.Join(", ", tags)}");
        return tags.ToArray();
    }

    private static KyRecipe RecipeOf(ItemSpec s)
    {
        if (RuleLog.Take("KyItemsContributions.RecipeOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.RecipeOf", RuleLog.StatusSeconds,
                $"KyItemsContributions.RecipeOf(s={RuleLog.Shown(s)})");
        }

        if (!s.HasRecipe && s.Kind != ItemKind.Piece)
        {
            return
                // a piece always has a recipe: its requirements and a station (the workbench when it names none, as
                // before)
                null;
        }

        string station = s.HasRecipe ? s.Station : ItemCatalog.Workbench;
        IList<CostLine> cost = s.Cost;
        var resources = new KyResource[cost.Count];
        for (int i = 0; i < resources.Length; i++)
        {
            resources[i] = new KyResource(cost[i].Prefab, cost[i].Amount);
        }

        var recipeOf = new KyRecipe
        {
            CraftingStation = station, MinStationLevel = s.StationLevel, Amount = s.Yield,
            Resources = resources
        };
        if (RuleLog.Take("KyItemsContributions.RecipeOf:119", RuleLog.StatusSeconds))
        {
            ModLog.Every("KyItemsContributions.RecipeOf:119", RuleLog.StatusSeconds,
                $"KyItemsContributions.RecipeOf: returns {recipeOf} (line 119)");
        }

        return recipeOf;
    }
}
