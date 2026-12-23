// PieceMaker.cs - makes one building piece of the catalog from a vanilla prefab

using System.Collections.Generic;
using System.Linq;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Infrastructure;
using GunPowdered.Features.Gunpowder.Infrastructure;
using GunPowdered.Features.MobileCannon.Infrastructure;
using GunPowdered.Features.Saltpeter.Infrastructure;
using GunPowdered.Features.Water.Infrastructure;
using GunPowdered.Integrations.KyRegistry;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.Items;

/// <summary>Clones, names and sets up a piece and gives it to KY-Items (the Hammer's KY-Items category).</summary>
internal static class PieceMaker
{
    /// <summary>Pieces cloned from the vanilla chest besides the station extensions.</summary>
    private static readonly HashSet<string> ChestClones = new()
    {
        GunPowderedPrefabs.LeachingVat, GunPowderedPrefabs.CannonStock, GunPowderedPrefabs.MobileCannon,
        GunPowderedPrefabs.RainBarrel
    };

    /// <summary>Expected outcome: the piece, or null when it could not be made.</summary>
    internal static Piece Make(ItemSpec s)
    {
        GameObject prefab = KyPrefabs.Clone(s.Id, s.CloneOf);
        Piece piece = prefab != null ? prefab.GetComponent<Piece>() : null;
        bool accepted = false;
        if (piece == null)
        {
            ModLog.Warn("PieceMaker: piece " + s.Id + " not made - could not clone " + s.CloneOf + " (prefab " +
                        (prefab != null) + ")");
        }
        else
        {
            KyPrefabs.Add(prefab);
            Describe(s, piece, prefab);
            accepted = KyItemsContributions.Contribute(s, prefab, true);
            if (!accepted)
            {
                ModLog.Warn("PieceMaker: KY-Items refused piece " + s.Id);
            }
        }

        ModLog.Verbose($"PieceMaker.Make: piece {s.Id} from {s.CloneOf}, returns a piece {accepted}");
        return accepted ? piece : null;
    }

    private static void Describe(ItemSpec s, Piece piece, GameObject prefab)
    {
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
        SetUpLook(s, prefab);
        Sprite icon = BundleVisuals.Icon(s.Id);
        if (icon != null)
        {
            piece.m_icon = icon;
        }

        ModLog.Verbose($"PieceMaker.Describe: {s.Id}, station {station != null}, own icon {icon != null}");
    }

    /// <summary>What needs the bundle look in place.</summary>
    private static void SetUpLook(ItemSpec s, GameObject prefab)
    {
        // D-140: stations and extensions glue side by side (snap points at ground level) and never overlap
        bool snaps = s.Id == GunPowderedPrefabs.LeachingVat || s.Id == GunPowderedPrefabs.PowderMill ||
                     StationOf(s.Id) != null;
        if (snaps)
        {
            StationSnapPoints.Configure(prefab);
        }
        else if (s.Id == GunPowderedPrefabs.CannonStock)
        {
            CannonSetup.ConfigureStock(prefab);
        }
        else if (s.Id == GunPowderedPrefabs.MobileCannon)
        {
            MobileCannonSetup.Configure(prefab); // cart clone, D-104
        }
        else
        {
            // the look is all this piece needs
        }

        ModLog.Verbose($"PieceMaker.SetUpLook: {s.Id}, snap points {snaps}");
    }

    /// <summary>
    ///     What the piece does in the world. Pieces cloned from the chest lose its container: they take items by
    ///     interacting, not through a window. The cannon stock and the Mobile Cannon get their behaviour with their
    ///     look.
    /// </summary>
    private static void AddBehaviour(ItemSpec s, GameObject prefab)
    {
        string station = StationOf(s.Id);
        bool fromChest = station != null || ChestClones.Contains(s.Id);
        bool chestGone = fromChest && Strip<Container>(prefab);
        if (station != null)
        {
            AddExtension(s, prefab, station);
        }
        else if (s.Id == GunPowderedPrefabs.LeachingVat)
        {
            prefab.AddComponent<LeachingVat>();
        }
        else if (s.Id == GunPowderedPrefabs.PowderMill)
        {
            AddMill(prefab);
        }
        else if (s.Id == GunPowderedPrefabs.RainBarrel)
        {
            prefab.AddComponent<RainBarrel>();
        }
        else
        {
            // nothing else to do for this piece
        }

        ModLog.Verbose($"PieceMaker.AddBehaviour: {s.Id}, chest removed {chestGone}, station {station ?? "none"}");
    }

    /// <summary>
    ///     D-137: the mill grinds by itself (PowderMill, a batch station like the Leaching Station) - the workbench's
    ///     crafting station goes, so there is no Craft menu and no roof rule (D-040: it works in the open); the arm
    ///     turns while it grinds (PowderMillSpin).
    /// </summary>
    private static void AddMill(GameObject prefab)
    {
        bool removed = Strip<CraftingStation>(prefab);
        prefab.AddComponent<PowderMill>();
        prefab.AddComponent<PowderMillSpin>();
        ModLog.Verbose($"PieceMaker.AddMill: the Powder Mill is automatic, crafting station removed {removed}");
    }

    /// <summary>D-129 / D-137: an extension holds no items, it only counts for its station near it.</summary>
    private static void AddExtension(ItemSpec s, GameObject prefab, string station)
    {
        BatchStationExtension extension = prefab.AddComponent<BatchStationExtension>();
        extension.Station = station;
        extension.Kind = s.Id;

        // D-138: the two flametal ovens show a fire behind their panes while their station runs
        bool oven = s.Id == GunPowderedPrefabs.FlametalHeater || s.Id == GunPowderedPrefabs.MillOven;
        if (oven)
        {
            prefab.AddComponent<ExtensionFire>();
        }

        ModLog.Verbose($"PieceMaker.AddExtension: {s.Id} is an extension of {station}, with a fire {oven}");
    }

    private static bool Strip<T>(GameObject prefab) where T : Component
    {
        T part = prefab.GetComponent<T>();
        bool there = part != null;
        if (there)
        {
            Object.DestroyImmediate(part);
        }

        ModLog.Verbose($"PieceMaker.Strip: {typeof(T).Name} of {prefab.name}, returns {there}");
        return there;
    }

    /// <summary>The station an extension piece belongs to (its prefab name), or null for another piece.</summary>
    private static string StationOf(string id)
    {
        string station = null;
        if (Lists(ItemCatalog.LeachingExtensions, id))
        {
            station = GunPowderedPrefabs.LeachingVat;
        }
        else if (Lists(ItemCatalog.MillExtensions, id))
        {
            station = GunPowderedPrefabs.PowderMill;
        }
        else
        {
            // no extension
        }

        ModLog.Verbose($"PieceMaker.StationOf: {id}, returns {station ?? "none"}");
        return station;
    }

    private static bool Lists(IEnumerable<ItemSpec> specs, string id)
    {
        bool found = specs.Any(e => e.Id == id);
        ModLog.Verbose($"PieceMaker.Lists: {id}, returns {found}");
        return found;
    }
}
