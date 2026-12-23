// ItemRegistry.cs - Turns the pure entries into KydlCore items (KyItems), pieces and deposit prefabs

using System;
using System.Collections.Generic;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Infrastructure;
using GunPowdered.Features.Dynamite.Infrastructure;
using GunPowdered.Features.ExplosiveArrows.Infrastructure;
using GunPowdered.Features.Grenades.Infrastructure;
using GunPowdered.Features.Gunpowder.Infrastructure;
using GunPowdered.Features.MobileCannon.Infrastructure;
using GunPowdered.Features.Musket.Infrastructure;
using GunPowdered.Features.Saltpeter.Infrastructure;
using GunPowdered.Features.Water.Infrastructure;
using GunPowdered.Integrations.KyRegistry;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Integrations.Items;

/// <summary>
///     Turns the pure <see cref="ItemCatalog" /> entries into KydlCore items (KyItems), pieces and deposit prefabs
///     (KyPrefabs), cloned from vanilla placeholders (D-013). Everything is registered once, whatever the switches say,
///     because saves and worlds store these prefabs; a feature switched off only disables the recipes and pieces
///     (<see cref="SetEnabled" />), so a config change applies at once (PROJECT_RULES 17).
/// </summary>
internal static partial class ItemRegistry
{
    private static readonly Dictionary<string, FeatureSet> Sets = new();

    /// <summary>Recipes that wait for a world key (D-108): item id -> key.</summary>
    private static readonly Dictionary<string, string> Keyed = new();

    private static bool _hooked, _created;
    private static ObjectDB _recipeDb;
    private static readonly Dictionary<string, Recipe> RecipeCache = new();

    /// <summary>
    ///     Remembers what a feature adds; the game objects are created when the vanilla prefabs are available. Expected
    ///     outcome: the feature's specs are queued.
    /// </summary>
    internal static bool Register(string featureId, params ItemSpec[] specs)
    {
        FeatureSet set;
        if (!Sets.TryGetValue(featureId, out set))
        {
            set = new FeatureSet();
            Sets[featureId] = set;
        }

        set.Specs.AddRange(specs);
        if (!_hooked)
        {
            KyPrefabs.WhenVanillaAvailable(
                // runs now when the vanilla prefabs are there already, and again on every later ObjectDB copy
                // (CreateAll skips then)
                CreateAll);
            _hooked = true;
        }

        ModLog.Verbose("ItemRegistry: " + featureId + " queued " + specs.Length + " entr" +
                       (specs.Length == 1 ? "y" : "ies"));
        return set.Specs.Count >= specs.Length;
    }

    /// <summary>
    ///     Turns a feature's recipes and pieces on or off. Expected outcome: every recipe and piece of the feature has
    ///     the asked state.
    /// </summary>
    internal static bool SetEnabled(string featureId, bool on)
    {
        bool known = Sets.TryGetValue(featureId, out FeatureSet set);
        bool state = !known;
        if (known)
        {
            foreach (string id in set.RecipeIds)
            {
                SwitchRecipe(id, on);
            }

            foreach (Piece p in set.Pieces)
            {
                p.m_enabled = on;
            }

            state = set.RecipeIds.TrueForAll(id => HasState(id, on)) && set.Pieces.TrueForAll(p => p.m_enabled == on);
        }

        ModLog.Verbose("ItemRegistry: " + featureId + " recipes and pieces " + (on ? "on" : "off") + ", known " +
                       known + ", state ok " + state);
        return state;
    }

    private static void SwitchRecipe(string id, bool featureOn)
    {
        Recipe r = RecipeOf(id);
        if (r != null)
        {
            r.m_enabled = RecipeGate.IsOn(featureOn, KeyOf(id), HasKey);
        }

        ModLog.Verbose($"ItemRegistry.SwitchRecipe: {id}, feature on {featureOn}, recipe there {r != null}");
    }

    private static bool HasState(string id, bool featureOn)
    {
        Recipe r = RecipeOf(id);
        bool right = r == null || r.m_enabled == RecipeGate.IsOn(featureOn, KeyOf(id), HasKey);
        ModLog.Verbose($"ItemRegistry.HasState: {id}, feature on {featureOn}, returns {right}");
        return right;
    }

    /// <summary>
    ///     Puts the world-key state on the recipes that wait for a key (D-108). Called before the game discovers or
    ///     lists recipes (RecipeGatePatch), so the recipe shows up once Fader is dead and not a moment before. Expected
    ///     outcome: the number of keyed recipes that are on.
    /// </summary>
    internal static int RefreshKeyed()
    {
        int on = 0;
        foreach (KeyValuePair<string, FeatureSet> pair in Sets)
        {
            bool featureOn = FeatureSwitches.IsOn(pair.Key);
            foreach (string id in pair.Value.RecipeIds)
            {
                on += RefreshRecipe(id, featureOn) ? 1 : 0;
            }
        }

        if (RuleLog.Due("ItemRegistry.RefreshKeyed", RuleLog.StatusSeconds))
        {
            ModLog.Every("ItemRegistry.RefreshKeyed", RuleLog.StatusSeconds,
                $"ItemRegistry.RefreshKeyed: returns {on}");
        }

        return on;
    }

    /// <summary>
    ///     ObjectDB makes its recipes anew with every world: the switch state goes on again before the game lists them.
    ///     True when the recipe waits for a world key and is on.
    /// </summary>
    private static bool RefreshRecipe(string id, bool featureOn)
    {
        Recipe recipe = RecipeOf(id);
        string key = KeyOf(id);
        bool want = recipe != null && RecipeGate.IsOn(featureOn, key, HasKey);
        if (recipe != null && recipe.m_enabled != want)
        {
            recipe.m_enabled = want;
            ModLog.State("recipe " + id, want ? "off" : "on", want ? "on" : "off",
                key == null ? "no world key" : $"world key {key} {HasKey(key)}");
        }

        bool keyedOn = want && key != null;
        if (RuleLog.Due("ItemRegistry.RefreshRecipe", RuleLog.StatusSeconds))
        {
            ModLog.Every("ItemRegistry.RefreshRecipe", RuleLog.StatusSeconds,
                $"ItemRegistry.RefreshRecipe: {id}, in ObjectDB {recipe != null}, wanted {want}, returns {keyedOn}");
        }

        return keyedOn;
    }

    private static string KeyOf(string id)
    {
        Keyed.TryGetValue(id, out string key);
        if (RuleLog.Due("ItemRegistry.KeyOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("ItemRegistry.KeyOf", RuleLog.StatusSeconds,
                $"ItemRegistry.KeyOf: {id}, returns {key ?? "null (it waits for no world key)"}");
        }

        return key;
    }

    /// <summary>
    ///     The recipe KydlCore made for an item (KyItems.Contribute: "Recipe_" + prefab name) in the ObjectDB that is
    ///     awake now; null before it is there.
    /// </summary>
    private static Recipe RecipeOf(string id)
    {
        ObjectDB db = ObjectDB.instance;
        if (!ReferenceEquals(db, _recipeDb))
        {
            RecipeCache.Clear();
            _recipeDb = db;
        }

        Recipe recipe = null;
        bool cached = db != null && RecipeCache.TryGetValue(id, out recipe) && recipe != null;
        if (db != null && !cached)
        {
            string name = "Recipe_" + id;
            recipe = db.m_recipes.Find(r => r != null && r.name == name);
            if (recipe != null)
            {
                RecipeCache[id] = recipe;
            }
        }

        if (RuleLog.Due("ItemRegistry.RecipeOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("ItemRegistry.RecipeOf", RuleLog.StatusSeconds,
                $"ItemRegistry.RecipeOf: {id}, ObjectDB there {db != null}, cached {cached}, found {recipe != null}");
        }

        return recipe;
    }

    private static bool HasKey(string key)
    {
        bool hasKeyResult = ZoneSystem.instance != null && ZoneSystem.instance.GetGlobalKey(key);
        if (RuleLog.Due("ItemRegistry.HasKey:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("ItemRegistry.HasKey:3", RuleLog.StatusSeconds,
                $"ItemRegistry.HasKey: returns {RuleLog.Shown(hasKeyResult)}");
        }

        return hasKeyResult;
    }

    private static void CreateAll()
    {
        // WhenVanillaAvailable runs again on every later ObjectDB copy
        bool first = !_created;
        _created = true;
        ModLog.Verbose($"ItemRegistry.CreateAll: {Sets.Count} feature(s), first call {first}");
        if (first)
        {
            // items first (the guano deposit points at the Bat Guano item), then pieces, then deposits
            foreach (KeyValuePair<string, FeatureSet> pair in Sets)
            {
                Create(pair.Key, "items", pair.Value, CreateItem, ItemKind.Material, ItemKind.Tool, ItemKind.Weapon);
            }

            foreach (KeyValuePair<string, FeatureSet> pair in Sets)
            {
                Create(pair.Key, "pieces", pair.Value, CreatePiece, ItemKind.Piece);
                Create(pair.Key, "deposits", pair.Value, (s, _) => DepositMaker.Make(s), ItemKind.Deposit);
            }

            foreach (KeyValuePair<string, FeatureSet> pair in Sets)
            {
                SetEnabled(pair.Key, FeatureSwitches.IsOn(pair.Key));
            }

            KyItemsContributions.Start(); // the item viewer lists every item and piece of the mod
        }
    }

    /// <summary>Makes a feature's specs of the given kinds; one that fails does not stop the other features.</summary>
    private static void Create(string feature, string what, FeatureSet set, Action<ItemSpec, FeatureSet> make,
        params ItemKind[] kinds)
    {
        try
        {
            foreach (ItemSpec s in set.Specs.FindAll(s => Array.IndexOf(kinds, s.Kind) >= 0))
            {
                make(s, set);
            }

            ModLog.Verbose($"ItemRegistry.Create: {what} of {feature} are made");
        }
        catch (Exception e)
        {
            // foreign code: another mod's listener ran here - its exception types are not ours to know, so the
            // catch-all is the only catch
            ModLog.Warn("ItemRegistry: creating the " + what + " of " + feature + " failed (" + e.GetType().FullName +
                        "): " + e.Message + "\n" + e.StackTrace);
        }
    }

    private static void CreateItem(ItemSpec s, FeatureSet set)
    {
        bool made = ItemMaker.Make(s);
        if (made && s.HasRecipe)
        {
            set.RecipeIds.Add(s.Id);
            if (s.RequiredGlobalKey != null)
            {
                Keyed[s.Id] = s.RequiredGlobalKey;
            }
        }

        ModLog.Verbose($"ItemRegistry.CreateItem: {s.Id}, made {made}, world key {s.RequiredGlobalKey ?? "none"}");
    }

    private static void CreatePiece(ItemSpec s, FeatureSet set)
    {
        Piece piece = PieceMaker.Make(s);
        if (piece != null)
        {
            set.Pieces.Add(piece);
        }

        ModLog.Verbose($"ItemRegistry.CreatePiece: {s.Id}, made {piece != null}");
    }

    private sealed class FeatureSet
    {
        internal readonly List<Piece> Pieces = new();
        internal readonly List<string> RecipeIds = new();
        internal readonly List<ItemSpec> Specs = new();
    }
}
