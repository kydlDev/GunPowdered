// StationPlacement.cs - The game side of the station placement rules (D-140, StationPlacementRules): turns an ...

using System.Linq;
using System;
using System.Collections.Generic;
using GunPowdered.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.Valheim;

/// <summary>
///     The game side of the station placement rules (D-140, StationPlacementRules): turns an extension's build ghost
///     red (Invalid) when it would stand on a batch station, and keeps snapping to the allowed pairs (an extension to
///     its own base station only; nothing else uses the stations' or extensions' points). Called from
///     StationPlacementPatch after the game's own placement code ran.
/// </summary>
internal static class StationPlacement
{
    private const double PlaceLogSeconds = 5d;

    private static readonly AccessTools.FieldRef<Player, GameObject> Ghost =
        AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");

    private static readonly AccessTools.FieldRef<Player, Player.PlacementStatus> Status =
        AccessTools.FieldRefAccess<Player, Player.PlacementStatus>("m_placementStatus");

    private static readonly AccessTools.FieldRef<Player, List<Transform>> GhostPoints =
        AccessTools.FieldRefAccess<Player, List<Transform>>("m_tempSnapPoints1");

    private static readonly AccessTools.FieldRef<Player, List<Transform>> TargetPoints =
        AccessTools.FieldRefAccess<Player, List<Transform>>("m_tempSnapPoints2");

    private static readonly AccessTools.FieldRef<Player, int> ManualPoint =
        AccessTools.FieldRefAccess<Player, int>("m_manualSnapPoint");

    private static readonly Action<Player, bool> SetGhostValid =
        AccessTools.MethodDelegate<Action<Player, bool>>(AccessTools.Method(typeof(Player), "SetPlacementGhostValid"));

    /// <summary>
    ///     After the game placed the ghost: an extension ghost standing on a batch station turns red. Expected outcome:
    ///     the status is Invalid only for that case.
    /// </summary>
    internal static void CheckGhost(Player player)
    {
        GameObject ghost = Ghost(player);
        if (ghost == null || !ghost.activeSelf || Status(player) != Player.PlacementStatus.Valid)
        {
            if (RuleLog.Take("StationPlacement.CheckGhost:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("StationPlacement.CheckGhost:none", RuleLog.StatusSeconds,
                    $"StationPlacement.CheckGhost: no ghost or not valid - returns - player={RuleLog.Shown(player)}");
            }

            return;
        }

        if (ghost.GetComponent<BatchStationExtension>() == null)
        {
            if (RuleLog.Take("StationPlacement.CheckGhost:other", RuleLog.StatusSeconds))
            {
                ModLog.Every("StationPlacement.CheckGhost:other", RuleLog.StatusSeconds,
                    $"StationPlacement.CheckGhost: not an extension - returns - player={RuleLog.Shown(player)}");
            }

            return;
        }

        var under = BatchStation.StandsOn(ghost.transform.position);
        if (under == null)
        {
            if (RuleLog.Take("StationPlacement.CheckGhost:free", RuleLog.StatusSeconds))
            {
                ModLog.Every("StationPlacement.CheckGhost:free", RuleLog.StatusSeconds,
                    $"StationPlacement.CheckGhost: on no station - returns - player={RuleLog.Shown(player)}");
            }

            return;
        }

        Status(player) = Player.PlacementStatus.Invalid;
        SetGhostValid(player, false);
        if (RuleLog.Take("station-placement-on-top", PlaceLogSeconds))
        {
            ModLog.Every("station-placement-on-top", PlaceLogSeconds,
                $"StationPlacement: {ghost.name} would stand on {under.StationKey} at {under.transform.position:0.0} " +
                    $"- red (D-140)");
        }
    }

    /// <summary>
    ///     After the game chose the closest snap pair: a pair the rules forbid is replaced by the closest allowed pair,
    ///     or no snap. Expected outcome: result/a/b describe an allowed pair or false.
    /// </summary>
    internal static void FilterSnap(Player player, Transform ghost, float maxDistance, ref Transform a, ref Transform b,
        ref bool result)
    {
        bool snapped = result && b != null && ghost != null;
        BatchStationExtension ext = snapped ? ghost.GetComponent<BatchStationExtension>() : null;
        string ghostOf = ext != null ? ext.Station : null;
        bool refused = snapped && !Allowed(ghostOf, b);
        if (refused)
        {
            result = NextBest(player, ghostOf, maxDistance, out a, out b);
        }

        if (RuleLog.Take("StationPlacement.FilterSnap", RuleLog.StatusSeconds))
        {
            ModLog.Every("StationPlacement.FilterSnap", RuleLog.StatusSeconds,
                $"StationPlacement.FilterSnap: the game snapped {snapped}, refused {refused}, snaps now {result}");
        }
    }

    /// <summary>The nearest pair of snap points that may touch; false when there is none in reach.</summary>
    private static bool NextBest(Player player, string ghostOf, float maxDistance, out Transform a, out Transform b)
    {
        List<Transform> mine = GhostPoints(player);
        List<Transform> allowed = TargetPoints(player).FindAll(t => Allowed(ghostOf, t));
        int manual = ManualPoint(player);
        float best = maxDistance;
        a = null;
        b = null;
        foreach (Transform m in manual >= 0 ? mine.Skip(manual).Take(1) : mine)
        {
            foreach (Transform t in allowed)
            {
                float d = Vector3.Distance(m.position, t.position);
                if (d < best || (a == null && d <= maxDistance))
                {
                    best = d;
                    a = m;
                    b = t;
                }
            }
        }

        if (RuleLog.Take("StationPlacement.NextBest", RuleLog.StatusSeconds))
        {
            ModLog.Every("StationPlacement.NextBest", RuleLog.StatusSeconds,
                $"StationPlacement.NextBest: {mine.Count} own points, {allowed.Count} allowed, found {a != null}");
        }

        return a != null;
    }

    private static bool Allowed(string ghostOf, Transform point)
    {
        BatchStation station = point.GetComponentInParent<BatchStation>();
        BatchStationExtension ext = point.GetComponentInParent<BatchStationExtension>();
        bool ok = StationPlacementRules.SnapAllowed(ghostOf, station != null ? station.StationKey : null,
            ext != null ? ext.Station : null);
        if (RuleLog.Take("StationPlacement.Allowed", RuleLog.StatusSeconds))
        {
            ModLog.Every("StationPlacement.Allowed", RuleLog.StatusSeconds,
                $"StationPlacement.Allowed({ghostOf ?? "-"}, {point.name}): returns {ok}");
        }

        return ok;
    }
}
