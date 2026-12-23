// CaveEntryRules.cs - When guano goes into a cave (D-033, user 2026-11-18): the first time a player walks in ...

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
    /// <summary>
    ///     The cave kind of a location (by its prefab name) or of its dungeon generator; null when guano never goes
    ///     there.
    /// </summary>
    public static CaveKind? KindOf(string locationName, string generatorName)
    {
        if (RuleLog.Due("CaveEntryRules.KindOf", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CaveEntryRules.KindOf", RuleLog.StatusSeconds,
                $"CaveEntryRules.KindOf(locationName={RuleLog.Shown(locationName)}, " +
                    $"generatorName={RuleLog.Shown(generatorName)})");
        }

        // Stryker disable String : any fallback text without the cave words gives the same answer as an empty name
        string loc = locationName ?? string.Empty;
        string gen = generatorName ?? string.Empty;
        // Stryker restore String
        if (Contains(loc, "Sunken") || Contains(gen, "Sunken"))
        {
            if (RuleLog.Due("CaveEntryRules.KindOf:20", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CaveEntryRules.KindOf:20", RuleLog.StatusSeconds,
                    $"CaveEntryRules.KindOf: returns null because Contains(loc, \"Sunken\") || Contains(gen, " +
                        $"\"Sunken\") (line 20) - locationName={RuleLog.Shown(locationName)}, " +
                        $"generatorName={RuleLog.Shown(generatorName)}");
            }

            return null;
        }

        // D-166 (user 2026-11-23): Hildir's crypt (a special Burial Chamber) and Hildir's cave (a special mountain cave
        // with bats) get guano like their kind; Hildir's other locations (camp, fortress) are no caves.
        if (Contains(loc, "Hildir") || Contains(gen, "Hildir"))
        {
            CaveKind? hildir = Contains(loc, "crypt") || Contains(gen, "Crypt") ? CaveKind.TrollCaveOrBurialChamber
                : Contains(loc, "cave") || Contains(gen, "Cave") ? CaveKind.MountainCave : null;
            if (RuleLog.Due("CaveEntryRules.KindOf:hildir", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CaveEntryRules.KindOf:hildir", RuleLog.StatusSeconds,
                    $"CaveEntryRules.KindOf: returns {RuleLog.Shown(hildir)} (Hildir)");
            }

            return hildir;
        }

        if (loc.StartsWith("TrollCave", StringComparison.Ordinal))
        {
            CaveKind kindOf = CaveKind.TrollCaveOrBurialChamber;
            if (RuleLog.Due("CaveEntryRules.KindOf:30", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CaveEntryRules.KindOf:30", RuleLog.StatusSeconds,
                    $"CaveEntryRules.KindOf: returns {kindOf} because loc.StartsWith(\"TrollCave\", " +
                        $"StringComparison.Ordinal) (line 30)");
            }

            return kindOf;
        }

        if (loc.StartsWith("Crypt", StringComparison.Ordinal))
        {
            CaveKind kindOfResult = CaveKind.TrollCaveOrBurialChamber;
            if (RuleLog.Due("CaveEntryRules.KindOf:31", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CaveEntryRules.KindOf:31", RuleLog.StatusSeconds,
                    $"CaveEntryRules.KindOf: returns {kindOfResult} because loc.StartsWith(\"Crypt\", " +
                        $"StringComparison.Ordinal) (line 31)");
            }

            return kindOfResult;
        }

        if (loc.StartsWith("MountainCave", StringComparison.Ordinal))
        {
            CaveKind kindOfValue = CaveKind.MountainCave;
            if (RuleLog.Due("CaveEntryRules.KindOf:32", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CaveEntryRules.KindOf:32", RuleLog.StatusSeconds,
                    $"CaveEntryRules.KindOf: returns {kindOfValue} because loc.StartsWith(\"MountainCave\", " +
                        $"StringComparison.Ordinal) (line 32)");
            }

            return kindOfValue;
        }

        if (gen.StartsWith("DG_ForestCrypt", StringComparison.Ordinal) ||
            gen.StartsWith("DG_HalfBurried_ForestCrypt", StringComparison.Ordinal))
        {
            CaveKind kindOf2 = CaveKind.TrollCaveOrBurialChamber;
            if (RuleLog.Due("CaveEntryRules.KindOf:33", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CaveEntryRules.KindOf:33", RuleLog.StatusSeconds,
                    $"CaveEntryRules.KindOf: returns {kindOf2} because gen.StartsWith(\"DG_ForestCrypt\", " +
                        $"StringComparison.Ordinal) || gen.StartsWith(\"DG_HalfBurried_ForestCrypt\", " +
                        $"StringComparison.Ordinal) (line 33)");
            }

            return kindOf2;
        }

        if (gen.StartsWith("DG_Cave", StringComparison.Ordinal))
        {
            CaveKind kindOf3 = CaveKind.MountainCave;
            if (RuleLog.Due("CaveEntryRules.KindOf:34", RuleLog.StatusSeconds))
            {
                RuleLog.Every("CaveEntryRules.KindOf:34", RuleLog.StatusSeconds,
                    $"CaveEntryRules.KindOf: returns {kindOf3} because gen.StartsWith(\"DG_Cave\", " +
                        $"StringComparison.Ordinal) (line 34)");
            }

            return kindOf3;
        }

        if (RuleLog.Due("CaveEntryRules.KindOf:35", RuleLog.StatusSeconds))
        {
            RuleLog.Every("CaveEntryRules.KindOf:35", RuleLog.StatusSeconds,
                $"CaveEntryRules.KindOf: returns null (line 35) - locationName={RuleLog.Shown(locationName)}, " +
                    $"generatorName={RuleLog.Shown(generatorName)}");
        }

        return null;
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
