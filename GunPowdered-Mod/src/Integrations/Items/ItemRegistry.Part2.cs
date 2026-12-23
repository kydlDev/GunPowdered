// ItemRegistry.Part2.cs - more members of ItemRegistry (class split: no class over 500 lines)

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

internal static partial class ItemRegistry
{
    private static void CreateItem(ItemSpec s, FeatureSet set)
    {
        GameObject prefab = KyPrefabs.Clone(s.Id, s.CloneOf);
        ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
        if (drop == null)
        {
            ModLog.Warn("ItemRegistry: item " + s.Id + " not made - could not clone " + s.CloneOf + " (prefab " +
                        (prefab != null) + ")");
            return;
        }

        // findable by name for the set-up below (an ingredient, a projectile) before KyItems puts it into the game
        KyPrefabs.Add(prefab);

        ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
        shared.m_name = s.Name;
        shared.m_description = s.Description;
        shared.m_weight = s.Weight;
        drop.m_itemData.m_dropPrefab = prefab;
        shared.m_maxStackSize = s.Stack;
        BundleVisuals.Apply(s.Id, prefab);
        Sprite icon = BundleVisuals.Icon(s.Id);
        if (icon != null)
        {
            shared.m_icons = new[] { icon };
        }

        if (s.HasRecipe)
        {
            set.RecipeIds.Add(s.Id);
            if (s.RequiredGlobalKey != null)
            {
                Keyed[s.Id] = s.RequiredGlobalKey;
            }
        }

        if (s.Id == GunPowderedPrefabs.SpikedGrenade)
        {
            GrenadeSetup.Configure(prefab);
        }

        if (s.Id == GunPowderedPrefabs.CannonBall || s.Id == GunPowderedPrefabs.FlametalCannonBall)
        {
            CannonSetup.ConfigureBall(prefab);
        }

        if (s.Id == GunPowderedPrefabs.Musket)
        {
            MusketSetup.Configure(prefab);
        }

        if (s.Id == GunPowderedPrefabs.Dynamite)
        {
            DynamiteSetup.Configure(prefab);
        }

        if (s.Id == GunPowderedPrefabs.DeepNorthPack)
        {
            DynamiteSetup.ConfigurePack(prefab);
        }

        if (s.Id == GunPowderedPrefabs.ExplosiveArrow)
        {
            ExplosiveArrowSetup.Configure(prefab);
        }

        ItemGroundModel.AddIfBoth(prefab); // T-017 / T-019: an item with a hand copy is drawn once on the ground
        if (!KyItemsContributions.Contribute(s, prefab, true))
        {
            ModLog.Warn("ItemRegistry: KY-Items refused item " + s.Id);
            return;
        }

        ModLog.Verbose("ItemRegistry: item " + s.Id + " cloned from " + s.CloneOf + ", stack " + s.Stack + ", recipe " +
                       s.HasRecipe + " at station level " + s.StationLevel);
    }

    private static void CreatePiece(ItemSpec s, FeatureSet set)
    {
        GameObject prefab = KyPrefabs.Clone(s.Id, s.CloneOf);
        Piece piece = prefab != null ? prefab.GetComponent<Piece>() : null;
        if (piece == null)
        {
            ModLog.Warn("ItemRegistry: piece " + s.Id + " not made - could not clone " + s.CloneOf + " (prefab " +
                        (prefab != null) + ")");
            return;
        }

        KyPrefabs.Add(prefab);
        piece.m_name = s.Name;
        piece.m_description = s.Description;
        piece.m_enabled = true;

        CraftingStation station = prefab.GetComponent<CraftingStation>();
        if (station != null)
        {
            station.m_name = s.Name; // the station's own name must differ from the workbench or recipes mix up
        }

        AddBehaviour(s, prefab);
        BundleVisuals.Apply(s.Id, prefab);
        if (s.Id == GunPowderedPrefabs.CannonStock)
        {
            CannonSetup.ConfigureStock(prefab); // needs the bundle look in place
        }

        if (s.Id == GunPowderedPrefabs.MobileCannon)
        {
            MobileCannonSetup.Configure(prefab); // cart clone, D-104
        }

        // D-140: stations and extensions glue side by side (snap points at ground level) and never overlap; needs the
        // bundle look in place
        if (s.Id == GunPowderedPrefabs.LeachingVat || s.Id == GunPowderedPrefabs.PowderMill || StationOf(s.Id) != null)
        {
            StationSnapPoints.Configure(prefab);
        }

        Sprite icon = BundleVisuals.Icon(s.Id);
        if (icon != null)
        {
            piece.m_icon = icon;
        }

        // KydlCore puts every piece into the Hammer's KY-Items build category (the user's own category) and fills
        // station and requirements
        if (!KyItemsContributions.Contribute(s, prefab, true))
        {
            ModLog.Warn("ItemRegistry: KY-Items refused piece " + s.Id);
            return;
        }

        set.Pieces.Add(piece);
        ModLog.Verbose("ItemRegistry: piece " + s.Id + " cloned from " + s.CloneOf);
    }

    // What the piece does in the world. Pieces cloned from the chest lose its container (they take items by
    // interacting, not through a window).
    private static void AddBehaviour(ItemSpec s, GameObject prefab)
    {
        if (s.Id == GunPowderedPrefabs.LeachingVat)
        {
            Container chest = prefab.GetComponent<Container>();
            if (chest != null)
            {
                Object.DestroyImmediate(chest);
            }

            prefab.AddComponent<LeachingVat>();
        }
        else if (s.Id == GunPowderedPrefabs.PowderMill)
        {
            // D-137: the mill grinds by itself (PowderMill, a batch station like the Leaching Station) - the
            // workbench's crafting station goes, so there is no Craft menu and no roof rule (D-040: it works in the
            // open); the arm turns while it grinds (PowderMillSpin)
            CraftingStation station = prefab.GetComponent<CraftingStation>();
            if (station != null)
            {
                Object.DestroyImmediate(station);
            }

            prefab.AddComponent<PowderMill>();
            prefab.AddComponent<PowderMillSpin>();
            ModLog.Verbose("ItemRegistry: Powder Mill is automatic (crafting station " +
                           (station != null ? "removed" : "was missing") + ")");
        }
        else if (s.Id == GunPowderedPrefabs.CannonStock || s.Id == GunPowderedPrefabs.MobileCannon)
        {
            // cloned from the chest: the stock holds no items, the cannon is mounted by interacting (CannonMount, added
            // by CannonSetup after the bundle look); the Mobile Cannon holds none either (its behaviour comes with the
            // T-009f stages)
            Container chest = prefab.GetComponent<Container>();
            if (chest != null)
            {
                Object.DestroyImmediate(chest);
            }
        }
        else if (StationOf(s.Id) != null)
        {
            // D-129 / D-137: cloned from the chest for its piece and network view; an extension holds no items, it only
            // counts for its station near it
            Container chest = prefab.GetComponent<Container>();
            if (chest != null)
            {
                Object.DestroyImmediate(chest);
            }

            BatchStationExtension extension = prefab.AddComponent<BatchStationExtension>();
            extension.Station = StationOf(s.Id);
            extension.Kind = s.Id;
            // D-138: the two flametal ovens show a fire behind their panes while their station runs
            if (s.Id == GunPowderedPrefabs.FlametalHeater || s.Id == GunPowderedPrefabs.MillOven)
            {
                prefab.AddComponent<ExtensionFire>();
            }

            ModLog.Verbose("ItemRegistry: " + s.Id + " is an extension of " + extension.Station);
        }
        else if (s.Id == GunPowderedPrefabs.RainBarrel)
        {
            Container chest = prefab.GetComponent<Container>();
            if (chest != null)
            {
                Object.DestroyImmediate(chest);
            }

            prefab.AddComponent<RainBarrel>();
        }
        else
        {
            // nothing else to do for this case
        }
    }

    // the station an extension piece belongs to (its prefab name), or null for a piece that is no extension
    private static string StationOf(string id)
    {
        foreach (ItemSpec e in ItemCatalog.LeachingExtensions)
        {
            if (e.Id == id)
            {
                if (RuleLog.Due("ItemRegistry.StationOf:vat", RuleLog.StatusSeconds))
                {
                    ModLog.Every("ItemRegistry.StationOf:vat", RuleLog.StatusSeconds,
                        $"ItemRegistry.StationOf({id}): returns the Leaching Station");
                }

                return GunPowderedPrefabs.LeachingVat;
            }
        }

        foreach (ItemSpec e in ItemCatalog.MillExtensions)
        {
            if (e.Id == id)
            {
                if (RuleLog.Due("ItemRegistry.StationOf:mill", RuleLog.StatusSeconds))
                {
                    ModLog.Every("ItemRegistry.StationOf:mill", RuleLog.StatusSeconds,
                        $"ItemRegistry.StationOf({id}): returns the Powder Mill");
                }

                return GunPowderedPrefabs.PowderMill;
            }
        }

        if (RuleLog.Due("ItemRegistry.StationOf:none", RuleLog.StatusSeconds))
        {
            ModLog.Every("ItemRegistry.StationOf:none", RuleLog.StatusSeconds,
                $"ItemRegistry.StationOf({id}): returns null");
        }

        return null;
    }

    // Deposits are Pickables: the vanilla Pickable respawns by itself, so the 2-day refill (D-154) is its respawn time.
    private static void CreateDeposit(ItemSpec s)
    {
        GameObject prefab = KyPrefabs.Clone(s.Id, s.CloneOf);
        if (prefab == null)
        {
            ModLog.Warn("ItemRegistry: could not clone " + s.CloneOf + " for " + s.Id);
            return;
        }

        // the vanilla sulfur rock can also be smashed for its drops; a deposit of ours is only picked, with the tool
        // the PickablePatch asks for
        Destructible smash = prefab.GetComponent<Destructible>();
        if (smash != null)
        {
            Object.DestroyImmediate(smash);
        }

        DropOnDestroyed smashDrops = prefab.GetComponent<DropOnDestroyed>();
        if (smashDrops != null)
        {
            Object.DestroyImmediate(smashDrops);
        }

        Pickable pick = prefab.GetComponent<Pickable>();
        if (pick != null)
        {
            string yields = s.Id == GunPowderedPrefabs.GuanoDeposit ? GunPowderedPrefabs.BatGuano : ItemCatalog.Sulfur;
            GameObject drop = KyPrefabs.Get(yields);
            if (drop != null)
            {
                pick.m_itemPrefab = drop;
            }

            pick.m_amount = 1;
            pick.m_overrideName = s.Name; // else the hover still says "Sulfur Rock"
            // the vanilla sulfur rock also drops extra Sulfur from its own table: a mud pick gave 4 instead of 2 and a
            // guano pick dropped Sulfur (run core1)
            int extra = pick.m_extraDrops != null && pick.m_extraDrops.m_drops != null
                ? pick.m_extraDrops.m_drops.Count
                : 0;
            pick.m_extraDrops = new DropTable();
            ModLog.Verbose("ItemRegistry: deposit " + s.Id + " - " + extra + " extra drop entr" +
                           (extra == 1 ? "y" : "ies") + " of " + s.CloneOf + " removed");
            pick.m_respawnTimeMinutes = (float)(DepositRefill.RefillAt(0d, ModSettings.DepositRefillDays.Value,
                DepositRefill.DefaultDayLengthSeconds) / 60d);
            pick.m_hideWhenPicked = null;
        }

        BundleVisuals.Apply(s.Id, prefab);
        // a deposit is hidden while it is not full (D-056 d): the Pickable hides its model when picked and shows it
        // again at the refill
        Transform model = prefab.transform.Find("gp_model");
        if (pick != null && model != null)
        {
            pick.m_hideWhenPicked = model.gameObject;
        }

        KyPrefabs.Add(prefab);
        KyItemsContributions.Contribute(s, prefab,
            false); // listed in KY-Items (Materials); the prefab itself goes into the network scene through KyPrefabs
        ModLog.Verbose("ItemRegistry: deposit " + s.Id + " cloned from " + s.CloneOf + ", respawn " +
                       (pick != null ? pick.m_respawnTimeMinutes.ToString("0.#") + " min" : "no Pickable"));
    }

    // Costs and yields come from the catalog (the Powder Mill's Gunpowder has no Craft-menu recipe since D-137).
    internal static IList<CostLine> CostsOf(ItemSpec s)
    {
        IList<CostLine> costsOfResult = Costs(s);
        if (RuleLog.Due("ItemRegistry.CostsOf:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("ItemRegistry.CostsOf:1", RuleLog.StatusSeconds,
                $"ItemRegistry.CostsOf: returns {RuleLog.Shown(costsOfResult)}");
        }

        return costsOfResult;
    }

    private static IList<CostLine> Costs(ItemSpec s)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"FeatureSet.Costs({s.Id}): returns {s.Cost.Count} line(s)");
        }

        return s.Cost;
    }

    internal static int YieldOf(ItemSpec s)
    {
        int yieldOfResult = Yield(s);
        if (RuleLog.Due("ItemRegistry.YieldOf:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("ItemRegistry.YieldOf:3", RuleLog.StatusSeconds,
                $"ItemRegistry.YieldOf: returns {RuleLog.Shown(yieldOfResult)}");
        }

        return yieldOfResult;
    }

    private static int Yield(ItemSpec s)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"FeatureSet.Yield({s.Id}): returns {s.Yield}");
        }

        return s.Yield;
    }
}
