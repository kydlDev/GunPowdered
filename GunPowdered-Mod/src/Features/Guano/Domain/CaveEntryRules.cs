// CaveEntryRules.cs - When guano goes into a cave (D-033, user 2026-11-18): the first time a player walks in ...

using System.Collections.Generic;
using System.Linq;
using System;
using GunPowdered.Core;

namespace GunPowdered.Features.Guano.Domain;

/// <summary>
///     When guano goes into a cave (D-033, user 2026-11-18): the first time a player walks in through the entrance,
///     while the teleport screen is up and the rooms below have their floors. Decides which locations count as which
///     kind of cave and whether this entry should place.
/// </summary>
public static class CaveEntryRules
{
    /// <summary>What a location's / a dungeon generator's name starts with, and the kind of cave it is.</summary>
    private static readonly Dictionary<string, CaveKind> LocationKinds = new()
    {
        { "TrollCave", CaveKind.TrollCaveOrBurialChamber },
        { "Crypt", CaveKind.TrollCaveOrBurialChamber },
        { "MountainCave", CaveKind.MountainCave }
    };

    private static readonly Dictionary<string, CaveKind> GeneratorKinds = new()
    {
        { "DG_ForestCrypt", CaveKind.TrollCaveOrBurialChamber },
        { "DG_HalfBurried_ForestCrypt", CaveKind.TrollCaveOrBurialChamber },
        { "DG_Cave", CaveKind.MountainCave }
    };

    /// <summary>
    ///     The cave kind of a location (by its prefab name) or of its dungeon generator; null when guano never goes
    ///     there.
    /// </summary>
    public static CaveKind? KindOf(string locationName, string generatorName)
    {
        // Stryker disable String : any fallback text without the cave words gives the same answer as an empty name
        string loc = locationName ?? string.Empty;
        string gen = generatorName ?? string.Empty;
        // Stryker restore String
        CaveKind? kind;
        if (Contains(loc, "Sunken") || Contains(gen, "Sunken"))
        {
            kind = null;
        }
        else if (Contains(loc, "Hildir") || Contains(gen, "Hildir"))
        {
            kind = HildirKind(loc, gen);
        }
        else
        {
            kind = FirstOf(LocationKinds, loc) ?? FirstOf(GeneratorKinds, gen);
        }

        if (RuleLog.Due("CaveEntryRules.KindOf", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CaveEntryRules.KindOf", RuleLog.StatusSeconds,
                $"CaveEntryRules.KindOf: location '{loc}', generator '{gen}', returns {RuleLog.Shown(kind)}");
        }

        return kind;
    }

    /// <summary>
    ///     D-166 (user 2026-11-23): Hildir's crypt (a special Burial Chamber) and Hildir's cave (a special mountain
    ///     cave with bats) get guano like their kind; Hildir's other locations (camp, fortress) are no caves.
    /// </summary>
    private static CaveKind? HildirKind(string loc, string gen)
    {
        CaveKind? kind = null;
        if (Contains(loc, "crypt") || Contains(gen, "Crypt"))
        {
            kind = CaveKind.TrollCaveOrBurialChamber;
        }
        else if (Contains(loc, "cave") || Contains(gen, "Cave"))
        {
            kind = CaveKind.MountainCave;
        }
        else
        {
            // no cave
        }

        if (RuleLog.Due("CaveEntryRules.HildirKind", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CaveEntryRules.HildirKind", RuleLog.StatusSeconds,
                $"CaveEntryRules.HildirKind: '{loc}', returns {RuleLog.Shown(kind)}");
        }

        return kind;
    }

    private static CaveKind? FirstOf(Dictionary<string, CaveKind> kinds, string name)
    {
        CaveKind? kind = kinds.Where(k => name.StartsWith(k.Key, StringComparison.Ordinal))
            .Select(k => (CaveKind?)k.Value).FirstOrDefault();
        if (RuleLog.Due("CaveEntryRules.FirstOf", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CaveEntryRules.FirstOf", RuleLog.StatusSeconds,
                $"CaveEntryRules.FirstOf: '{name}', returns {RuleLog.Shown(kind)}");
        }

        return kind;
    }

    /// <summary>
    ///     Place on this entry only when the player goes IN (not out), the location is a guano cave, and nobody placed
    ///     there before.
    /// </summary>
    public static bool ShouldPlace(bool goingIn, CaveKind? kind, bool alreadyPlaced)
    {
        bool shouldPlaceResult = goingIn && kind.HasValue && !alreadyPlaced;
        if (RuleLog.Due("CaveEntryRules.ShouldPlace:1", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CaveEntryRules.ShouldPlace:1", RuleLog.StatusSeconds,
                $"CaveEntryRules.ShouldPlace: returns {RuleLog.Shown(shouldPlaceResult)}");
        }

        return shouldPlaceResult;
    }

    // Stryker disable once StringMethod : LastIndexOf finds the part exactly when IndexOf does (only whether it is
    // found is used)
    private static bool Contains(string text, string part)
    {
        bool containsResult = text.IndexOf(part, StringComparison.Ordinal) >= 0;
        if (RuleLog.Due("CaveEntryRules.Contains:3", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CaveEntryRules.Contains:3", RuleLog.StatusSeconds,
                $"CaveEntryRules.Contains: returns {RuleLog.Shown(containsResult)}");
        }

        return containsResult;
    }
}
