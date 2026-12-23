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
        FeatureSet set;
        if (!Sets.TryGetValue(featureId, out set))
        {
            bool setEnabled = set == null;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"FeatureSet.SetEnabled: returns {setEnabled} because !Sets.TryGetValue(featureId, out set) " +
                        $"(line 60)");
            }

            return setEnabled;
        }

        foreach (string id in set.RecipeIds)
        {
            Recipe r = RecipeOf(id);
            if (r != null)
            {
                r.m_enabled = RecipeGate.IsOn(on, KeyOf(id), HasKey);
            }
        }

        foreach (Piece p in set.Pieces)
        {
            p.m_enabled = on;
        }

        bool state = set.RecipeIds.TrueForAll(id =>
        {
            Recipe r = RecipeOf(id);
            var setEnabledResult = r == null || r.m_enabled == RecipeGate.IsOn(on, KeyOf(id), HasKey);
            if (RuleLog.Due("ItemRegistry.SetEnabled:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("ItemRegistry.SetEnabled:1", RuleLog.StatusSeconds,
                    $"ItemRegistry.SetEnabled: returns {RuleLog.Shown(setEnabledResult)}");
            }

            return setEnabledResult;
        }) && set.Pieces.TrueForAll(p => p.m_enabled == on);
        ModLog.Verbose("ItemRegistry: " + featureId + " recipes and pieces " + (on ? "on" : "off") + ", state ok " +
                       state);
        return state;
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
            bool featureOn = IsOn(pair.Key);
            foreach (string id in pair.Value.RecipeIds)
            {
                Recipe recipe = RecipeOf(id);
                if (recipe == null)
                {
                    if (RuleLog.Due("FeatureSet.RefreshKeyed:77", RuleLog.StatusSeconds))
                    {
                        ModLog.Every("FeatureSet.RefreshKeyed:77", RuleLog.StatusSeconds,
                            $"FeatureSet.RefreshKeyed: skips to the next item (continue) because the recipe of {id} " +
                                $"is not in ObjectDB (line 77)");
                    }

                    continue;
                }

                string key = KeyOf(id);
                bool want = RecipeGate.IsOn(featureOn, key, HasKey);
                if (recipe.m_enabled != want)
                {
                    recipe.m_enabled =
                        // ObjectDB makes its recipes anew with every world: the switch state goes on again before the
                        // game lists them
                        want;
                    if (key != null)
                    {
                        ModLog.Info("ItemRegistry: recipe " + id + " now " + (want ? "on" : "off") + " (world key " +
                                    key + " " + HasKey(key) + ")");
                    }
                }

                if (want && key != null)
                {
                    on++;
                }
            }
        }

        int refreshKeyed = on;
        if (RuleLog.Due("FeatureSet.RefreshKeyed:86", RuleLog.StatusSeconds))
        {
            ModLog.Every("FeatureSet.RefreshKeyed:92", RuleLog.StatusSeconds,
                $"FeatureSet.RefreshKeyed: returns {refreshKeyed} (line 92)");
        }

        return refreshKeyed;
    }

    private static string KeyOf(string id)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"FeatureSet.KeyOf(id={RuleLog.Shown(id)})");
        }

        string key;
        if (Keyed.TryGetValue(id, out key))
        {
            string keyOf = key;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"FeatureSet.KeyOf: returns {keyOf} because the recipe waits for a world key (line 99)");
            }

            return keyOf;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"FeatureSet.KeyOf: returns null (line 100) - id={RuleLog.Shown(id)}");
        }

        return null;
    }

    /// <summary>
    ///     The recipe KydlCore made for an item (KyItems.Contribute: "Recipe_" + prefab name) in the ObjectDB that is
    ///     awake now; null before it is there.
    /// </summary>
    private static Recipe RecipeOf(string id)
    {
        ObjectDB db = ObjectDB.instance;
        if (db == null)
        {
            if (RuleLog.Due("ItemRegistry.RecipeOf:nodb", RuleLog.StatusSeconds))
            {
                ModLog.Every("ItemRegistry.RecipeOf:nodb", RuleLog.StatusSeconds,
                    $"ItemRegistry.RecipeOf({id}): returns null (no ObjectDB)");
            }

            return null;
        }

        if (!ReferenceEquals(db, _recipeDb))
        {
            RecipeCache.Clear();
            _recipeDb = db;
        }

        Recipe cached;
        if (RecipeCache.TryGetValue(id, out cached) && cached != null)
        {
            Recipe recipeOf = cached;
            if (RuleLog.Due("FeatureSet.RecipeOf:110", RuleLog.StatusSeconds))
            {
                ModLog.Every("FeatureSet.RecipeOf:110", RuleLog.StatusSeconds,
                    $"FeatureSet.RecipeOf: returns {recipeOf} because it is cached (line 110)");
            }

            return recipeOf;
        }

        string name = "Recipe_" + id;
        foreach (Recipe r in db.m_recipes)
        {
            if (r != null && r.name == name)
            {
                RecipeCache[id] = r;
                Recipe recipeOfResult = r;
                if (RuleLog.Due("FeatureSet.RecipeOf:113", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.RecipeOf:113", RuleLog.StatusSeconds,
                        $"FeatureSet.RecipeOf: returns {recipeOfResult} because the name matches (line 113)");
                }

                return recipeOfResult;
            }
        }

        if (RuleLog.Due("ItemRegistry.RecipeOf:none", RuleLog.StatusSeconds))
        {
            ModLog.Every("ItemRegistry.RecipeOf:none", RuleLog.StatusSeconds,
                $"ItemRegistry.RecipeOf({id}): returns null (not in ObjectDB yet)");
        }

        return null;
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
        if (_created)
        {
            ModLog.Verbose($"ItemRegistry.CreateAll: the prefabs exist already - returns - tick " +
                $"{System.Environment.TickCount}");
            return;
        } // WhenVanillaAvailable runs again on every later ObjectDB copy

        _created = true;
        foreach (KeyValuePair<string, FeatureSet> pair in Sets)
        {
            try
            {
                // items first (the guano deposit points at the Bat Guano item), then pieces, then deposits
                foreach (ItemSpec s in pair.Value.Specs)
                {
                    if (s.Kind == ItemKind.Material || s.Kind == ItemKind.Tool || s.Kind == ItemKind.Weapon)
                    {
                        CreateItem(s, pair.Value);
                    }
                }
            }
            catch (Exception e)
            {
                // foreign code: another mod's listener ran here - its exception types are not ours to know, so the
                // catch-all is the only catch
                ModLog.Warn("ItemRegistry: creating the items of " + pair.Key + " failed (" + e.GetType().FullName +
                            "): " + e.Message + "\n" + e.StackTrace);
            }
        }

        foreach (KeyValuePair<string, FeatureSet> pair in Sets)
        {
            try
            {
                foreach (ItemSpec s in pair.Value.Specs)
                {
                    if (s.Kind == ItemKind.Piece)
                    {
                        CreatePiece(s, pair.Value);
                    }
                }

                foreach (ItemSpec s in pair.Value.Specs)
                {
                    if (s.Kind == ItemKind.Deposit)
                    {
                        CreateDeposit(s);
                    }
                }

                pair.Value.Created = true;
            }
            catch (Exception e)
            {
                // foreign code: another mod's listener ran here - its exception types are not ours to know, so the
                // catch-all is the only catch
                ModLog.Warn("ItemRegistry: creating the pieces of " + pair.Key + " failed (" + e.GetType().FullName +
                            "): " + e.Message + "\n" + e.StackTrace);
            }
        }

        foreach (KeyValuePair<string, FeatureSet> pair in Sets)
        {
            SetEnabled(pair.Key, IsOn(pair.Key));
        }

        KyItemsContributions.Start(); // the item viewer lists every item and piece of the mod
    }

    private static string FeatureOf(FeatureSet set)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"FeatureSet.FeatureOf(set={RuleLog.Shown(set)})");
        }

        foreach (KeyValuePair<string, FeatureSet> pair in Sets)
        {
            if (pair.Value == set)
            {
                string featureOfResult = pair.Key;
                if (RuleLog.Due("ItemRegistry.FeatureOf:5", RuleLog.StatusSeconds))
                {
                    ModLog.Every("ItemRegistry.FeatureOf:5", RuleLog.StatusSeconds,
                        $"ItemRegistry.FeatureOf: returns {RuleLog.Shown(featureOfResult)} because pair.Value == set");
                }

                return featureOfResult;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"FeatureSet.FeatureOf: returns null (line 150) - set={RuleLog.Shown(set)}");
        }

        return null;
    }

    private sealed class FeatureSet
    {
        internal readonly List<Piece> Pieces = new();
        internal readonly List<string> RecipeIds = new();
        internal readonly List<ItemSpec> Specs = new();
        internal bool Created;
    }
}
