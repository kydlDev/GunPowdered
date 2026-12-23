// DynamiteSetup.Part2.cs - more members of DynamiteSetup (class split: no class over 500 lines)

using System;
using System.Collections;
using System.Text;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Features.Dynamite.Infrastructure;

internal static partial class DynamiteSetup
{
    private const float PlacePauseSeconds = 0.5f;
    private const int PlaceTries = 4;
    private const float CloserStep = 0.2f;
    private const float ExtraRayLength = 0.5f;
    private const float ProbeHeight = 0.18f;
    private const float ProbeRadius = 0.06f;

    /// <summary>The dynamite or pack the player holds, and its kind (null when neither).</summary>
    internal static ItemDrop.ItemData HeldKind(Player player, out ChargeKind kind)
    {
        if (RuleLog.Due("ChargeKind.HeldKind", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChargeKind.HeldKind", RuleLog.StatusSeconds,
                $"ChargeKind.HeldKind(player={RuleLog.Shown(player)})");
        }

        kind = null;
        ItemDrop.ItemData item = player != null ? player.GetCurrentWeapon() : null;
        if (item == null || item.m_dropPrefab == null)
        {
            if (RuleLog.Due("ChargeKind.HeldKind:216", RuleLog.StatusSeconds))
            {
                ModLog.Every("ChargeKind.HeldKind:216", RuleLog.StatusSeconds,
                    $"ChargeKind.HeldKind: returns null because item == null || item.m_dropPrefab == null (line 216) " +
                        $"- player={RuleLog.Shown(player)}, item={RuleLog.Shown(item)}");
            }

            return null;
        }

        foreach (ChargeKind k in Kinds)
        {
            if (item.m_dropPrefab.name == k.ItemId)
            {
                kind = k;
                ItemDrop.ItemData heldKind = item;
                if (RuleLog.Due("ChargeKind.HeldKind:217", RuleLog.StatusSeconds))
                {
                    ModLog.Every("ChargeKind.HeldKind:217", RuleLog.StatusSeconds,
                        $"ChargeKind.HeldKind: returns {heldKind} because item.m_dropPrefab.name == k.ItemId (line " +
                            $"217)");
                }

                return heldKind;
            }
        }

        if (RuleLog.Due("ChargeKind.HeldKind:218", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChargeKind.HeldKind:218", RuleLog.StatusSeconds,
                $"ChargeKind.HeldKind: returns null (line 218) - player={RuleLog.Shown(player)}");
        }

        return null;
    }

    /// <summary>
    ///     The attack button with dynamite in hand: one stick is set down <see cref="DynamiteRules.PlaceDistance" />
    ///     (1.2 m) in front of the player - the only distance a player can use (user 2026-11-24: tests no longer set it
    ///     farther away), on the ground or whatever stands there. Expected outcome: "placed at (x, y, z)", or why not
    ///     (also kept in <see cref="LastPlace" />).
    /// </summary>
    internal static string Place(Player player)
    {
        string r = PlaceStick(player);
        LastPlace = r;
        ModLog.Verbose("ChargeKind.Place: returns " + r);
        return r;
    }

    private static string PlaceStick(Player player)
    {
        const float metres = DynamiteRules.PlaceDistance;
        ItemDrop.ItemData held = HeldKind(player, out ChargeKind kind);
        if (held == null)
        {
            if (RuleLog.Due("ChargeKind.PlaceStick:241", RuleLog.StatusSeconds))
            {
                ModLog.Every("ChargeKind.PlaceStick:241", RuleLog.StatusSeconds,
                    $"ChargeKind.PlaceStick: returns \"no dynamite in hand\" because held == null (line 241) - " +
                        $"player={RuleLog.Shown(player)}, held={RuleLog.Shown(held)}");
            }

            return "no dynamite in hand";
        }

        if (kind.Charge == null)
        {
            string placeStick = "no charge prefab for " + kind.Name;
            if (RuleLog.Due("ChargeKind.PlaceStick:242", RuleLog.StatusSeconds))
            {
                ModLog.Every("ChargeKind.PlaceStick:242", RuleLog.StatusSeconds,
                    $"ChargeKind.PlaceStick: returns {placeStick} because kind.Charge == null (line 242)");
            }

            return placeStick;
        }

        if (Time.time - _lastPlaced < PlacePauseSeconds)
        {
            if (RuleLog.Due("ChargeKind.PlaceStick:243", RuleLog.StatusSeconds))
            {
                ModLog.Every("ChargeKind.PlaceStick:243", RuleLog.StatusSeconds,
                    $"ChargeKind.PlaceStick: returns \"too soon\" because Time.time - _lastPlaced < 0.5f (line 243) " +
                        $"- player={RuleLog.Shown(player)}");
            }

            return "too soon";
        }

        if (!FindSpot(player, metres, out Vector3 spot))
        {
            player.Message(MessageHud.MessageType.Center, DynamiteRules.NoGround);
            const string placeStickResult = DynamiteRules.NoGround;
            if (RuleLog.Due("ChargeKind.PlaceStick:247", RuleLog.StatusSeconds))
            {
                ModLog.Every("ChargeKind.PlaceStick:247", RuleLog.StatusSeconds,
                    $"ChargeKind.PlaceStick: returns {placeStickResult} (line 247)");
            }

            return placeStickResult;
        }

        player.StartEmote("kneel"); // D-148: the character bends down to set it on the ground (the game's own kneel)
        player.StartCoroutine(
            StandUp(player)); // D-158: the game's kneel stays until the player moves; stand up again after it
        Object.Instantiate(kind.Charge, spot, Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f));
        if (held.m_stack <= 1)
        {
            player.UnequipItem(held,
                // the last one: unequip first like the game's Attack.ConsumeItem, or its model stays in the hand
                // (Agent-10, lab a10packvis1)
                false);
        }

        player.GetInventory().RemoveItem(held, 1);
        _lastPlaced = Time.time;
        ModLog.Info("DynamiteSetup: " + player.GetPlayerName() + " set " + kind.Name + " down at " +
                    spot.ToString("0.00"));
        return "placed at " + spot.ToString("0.00");
    }

    /// <summary>
    ///     D-158 (user 2026-11-23: "have it get back up and not remain kneeled"): after
    ///     <see cref="DynamiteRules.KneelSeconds" /> the kneel is stopped, if the player is still in it (moving already
    ///     ended it). The game syncs the emote to every client.
    /// </summary>
    private static IEnumerator StandUp(Player player)
    {
        ModLog.Verbose("DynamiteSetup.StandUp: in " + DynamiteRules.KneelSeconds + " s");
        yield return new WaitForSeconds(DynamiteRules.KneelSeconds);
        ZNetView nview = player != null ? player.GetComponent<ZNetView>() : null;
        if (nview == null || !nview.IsValid() || nview.GetZDO().GetString(ZDOVars.s_emote) != "kneel")
        {
            ModLog.Verbose($"DynamiteSetup.StandUp: no longer kneeling - nothing to do - " +
                $"player={RuleLog.Shown(player)}");
            yield break;
        }

        StopEmote(player);
        ModLog.Info("DynamiteSetup: " + player.GetPlayerName() + " stands up after setting the dynamite down");
    }

    /// <summary>
    ///     D-148 (user 2026-11-21 12:25: placed from the outer side of a half-mined copper deposit, the stick ended on
    ///     its inner wall): where a stick goes - at chest height towards the wanted spot, stopping in front of anything
    ///     in the way; then straight down onto the first surface, which must be the ground the player stands on (a step
    ///     up or down at most); the stick's own space must be free, else it comes a little nearer. Expected outcome:
    ///     true with a visible spot on top of the surface, false when there is none.
    /// </summary>
    private static bool FindSpot(Player player, float metres, out Vector3 spot)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ChargeKind.FindSpot(player={RuleLog.Shown(player)}, metres={metres})");
        }

        spot = Vector3.zero;
        Vector3 feet = player.transform.position;
        Vector3 fwd = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
        Vector3 chest = feet + Vector3.up * DynamiteRules.ChestHeight;
        float blockedAt = Physics.SphereCast(chest, 0.1f, fwd, out RaycastHit block, metres + DynamiteRules.BlockMargin,
            PlaceMask, QueryTriggerInteraction.Ignore)
            ? block.distance
            : -1f;
        float d = DynamiteRules.ClearDistance(metres, blockedAt);
        var why = new StringBuilder();
        for (int tries = 0; tries < PlaceTries; tries++, d = Mathf.Max(DynamiteRules.NearestPlace, d - CloserStep))
        {
            Vector3 from = chest + fwd * d;
            if (!Physics.Raycast(from, Vector3.down, out RaycastHit ground,
                    DynamiteRules.ChestHeight + DynamiteRules.SurfaceBelow + ExtraRayLength, PlaceMask,
                    QueryTriggerInteraction.Ignore))
            {
                why.Append($"; {d:0.00} m: no surface below {from:0.00}{DeepBelow(from)}");
                if (RuleLog.Due("ChargeKind.FindSpot:296", RuleLog.StatusSeconds))
                {
                    ModLog.Every("ChargeKind.FindSpot:296", RuleLog.StatusSeconds,
                        $"ChargeKind.FindSpot: skips to the next item (continue) because !Physics.Raycast(from, " +
                            $"Vector3.down, out RaycastHit ground, DynamiteRules.ChestHeight + " +
                            $"DynamiteRules.SurfaceBelow + 0.5f, PlaceMask, QueryTriggerInteraction.Ignore) (line " +
                            $"296) - player={RuleLog.Shown(player)}, metres={RuleLog.Shown(metres)}");
                }

                continue;
            }

            if (!DynamiteRules.SurfaceOk(feet.y, ground.point.y))
            {
                why.Append(
                    $"; {d:0.00} m: {ground.collider.name} at {ground.point.y - feet.y:+0.00;-0.00} m from the feet");
                if (RuleLog.Due("ChargeKind.FindSpot:297", RuleLog.StatusSeconds))
                {
                    ModLog.Every("ChargeKind.FindSpot:297", RuleLog.StatusSeconds,
                        $"ChargeKind.FindSpot: skips to the next item (continue) because " +
                            $"!DynamiteRules.SurfaceOk(feet.y, ground.point.y) (line 297) - " +
                            $"player={RuleLog.Shown(player)}, metres={RuleLog.Shown(metres)}");
                }

                continue;
            }

            if (Physics.CheckSphere(ground.point + Vector3.up * ProbeHeight, ProbeRadius, PlaceMask,
                    QueryTriggerInteraction.Ignore))
            {
                why.Append($"; {d:0.00} m: space taken at {ground.point:0.00}");
                if (RuleLog.Due("ChargeKind.FindSpot:298", RuleLog.StatusSeconds))
                {
                    ModLog.Every("ChargeKind.FindSpot:298", RuleLog.StatusSeconds,
                        $"ChargeKind.FindSpot: skips to the next item (continue) because " +
                            $"Physics.CheckSphere(ground.point + Vector3.up * 0.18f, 0.06f, PlaceMask, " +
                            $"QueryTriggerInteraction.Ignore) (line 298) - player={RuleLog.Shown(player)}, " +
                            $"metres={RuleLog.Shown(metres)}");
                }

                continue;

            } // something sticks into the stick's space

            spot = ground.point;
            ModLog.Verbose(
                $"ChargeKind.FindSpot: wanted {metres:0.00} m, blocked at {blockedAt:0.00} m " +
                    $"({(blockedAt >= 0f ? block.collider.name : "nothing")}), set {d:0.00} m ahead on " +
                    $"{ground.collider.name} at {spot:0.00}, {ground.point.y - feet.y:+0.00;-0.00} m from the feet - " +
                    $"returns true");
            return true;
        }

        ModLog.Verbose(
            $"ChargeKind.FindSpot: no free ground within reach (blocked at {blockedAt:0.00} m, feet {feet:0.00}, " +
                $"facing {fwd:0.00}{why}) - returns false");
        return false;
    }

    // Diagnostics for a failed spot (a18g16b / a18g16d-2 visual-dynamite-kneel: "no surface below" on flat arena
    // ground): what a long ray finds and the terrain height the heightmap reports there, so a missing ground collider
    // and a real pit can be told apart. Only built when placing failed.
    private static string DeepBelow(Vector3 from)
    {
        if (RuleLog.Due("ChargeKind.DeepBelow", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChargeKind.DeepBelow", RuleLog.StatusSeconds, $"ChargeKind.DeepBelow(from={from})");
        }

        string hit = Physics.Raycast(from, Vector3.down, out RaycastHit far, 60f, PlaceMask,
            QueryTriggerInteraction.Ignore)
            ? $"first surface {far.collider.name} at y {far.point.y:0.00}"
            : "nothing within 60 m";
        float h = 0f;
        string terrain = Heightmap.GetHeight(from, out h) ? $"heightmap ground y {h:0.00}" : "no heightmap here";
        var hm = Heightmap.FindHeightmap(from);
        Collider col = hm != null ? hm.GetComponent<Collider>() : null;
        string state = "none";
        if (col != null)
        {
            state = col.enabled ? "on" : "off";
        }

        string deepBelow = $" ({hit}, {terrain}, heightmap collider {state})";
        if (RuleLog.Due("ChargeKind.DeepBelow:318", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChargeKind.DeepBelow:318", RuleLog.StatusSeconds,
                $"ChargeKind.DeepBelow: returns {deepBelow} (line 318)");
        }

        return deepBelow;
    }

    /// <summary>
    ///     The blast of one stick at <paramref name="at" /> (made by the stick's owner). Expected outcome: the number
    ///     of objects made (blast + crater).
    /// </summary>
    internal static int Blast(Vector3 at, Character owner)
    {
        int blastResult = Blast(StickKind, at, owner);
        if (RuleLog.Due("DynamiteSetup.Blast:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteSetup.Blast:1", RuleLog.StatusSeconds,
                $"DynamiteSetup.Blast: returns {RuleLog.Shown(blastResult)}");
        }

        return blastResult;
    }

    internal static int Blast(ChargeKind kind, Vector3 at, Character owner)
    {
        if (RuleLog.Due("ChargeKind.Blast", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChargeKind.Blast", RuleLog.StatusSeconds,
                $"ChargeKind.Blast(kind={RuleLog.Shown(kind)}, at={RuleLog.Shown(at)}, owner={RuleLog.Shown(owner)})");
        }

        int made = 0;
        if (kind.Explosion != null)
        {
            GameObject blast = Object.Instantiate(kind.Explosion, at, Quaternion.identity);
            foreach (Aoe a in blast.GetComponentsInChildren<Aoe>(true))
            {
                a.Setup(owner, Vector3.zero, -1f, null, null, null);
            }

            made++;
        }

        if (CraterPlacer.Place(kind.Crater, at, kind.CraterDepth(), kind.Name))
        {
            made++; // D-182: from the ground under the charge
        }

        int blastResult = made;
        if (RuleLog.Due("ChargeKind.Blast:339", RuleLog.StatusSeconds))
        {
            ModLog.Every("ChargeKind.Blast:339", RuleLog.StatusSeconds,
                $"ChargeKind.Blast: returns {blastResult} (line 339)");
        }

        return blastResult;
    }
}
