// CaveEntryPlacer.cs - Places a cave's Bat Guano the first time a player goes in through its entrance (D-033, ...

// kydl:read-only-observer - no creature is moved or commanded; the player's teleport is only watched, the placer spawns
// guano deposits

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Guano.Domain;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Features.Guano.Infrastructure;

/// <summary>
///     Places a cave's Bat Guano the first time a player goes in through its entrance (D-033, user 2026-11-18: "locate
///     the on-ground location of the entrance ... do the placement while the player is in the teleport screen"). A
///     cave's rooms sit ~5000 m up and have no floors while nobody is there, so placing when the world generates the
///     cave missed (Troll caves 0 of 6, mountain caves never ran). The location proxy's ZDO keeps a flag so a cave is
///     filled once, and its seed keeps the roll the same for every player.
/// </summary>
internal static class CaveEntryPlacer
{
    private const float SmallestInterior = 32f;
    private const float InteriorMargin = 16f;

    private const float ArriveDistance = 25f, MaxWaitSeconds = 20f, SettleSeconds = 0.5f;

    /// <summary>
    ///     Called after a successful dungeon teleport. Expected outcome: a placement run started when the target is a
    ///     guano cave not yet filled (logged as a decision).
    /// </summary>
    internal static void OnEntered(Player player, Location entranceLocation, Vector3 target, bool goingIn)
    {
        bool mine = player != null && player == Player.m_localPlayer;
        if (mine && ModSettings.FeatureOn(ModSettings.EnableGuano))
        {
            // the entrance's own location: looking it up by the target point picked an older cave that overlapped it
            // (run entry4)
            AskToFill(player, entranceLocation != null ? entranceLocation : Location.GetLocation(target), target,
                goingIn);
        }

        ModLog.Verbose($"CaveEntryPlacer.OnEntered: this client's player {mine}, going in {goingIn}");
    }

    /// <summary>
    ///     D-036: the proxy's owner decides who fills the cave (first asker wins), so two players entering at once
    ///     cannot both place.
    /// </summary>
    private static void AskToFill(Player player, Location loc, Vector3 target, bool goingIn)
    {
        ZNetView proxy = loc != null ? loc.GetComponentInParent<ZNetView>() : null;
        CaveClaim claim = proxy != null && proxy.IsValid() ? proxy.GetComponent<CaveClaim>() : null;
        string locName = loc != null ? Utils.GetPrefabName(loc.gameObject) : "none";
        CaveKind? kind = KindOf(loc, locName);
        bool placed = claim != null && claim.Placed;
        bool ask = claim != null && CaveEntryRules.ShouldPlace(goingIn, kind, placed);
        ModLog.Decision("cave entry", ask ? "ask the owner to fill" : "nothing to place",
            $"location {locName}, going in {goingIn}, placed before {placed}, proxy {proxy != null}, claim part " +
            (claim != null));
        if (ask)
        {
            CaveKind k = kind.GetValueOrDefault();
            claim.Request(granted => Fill(granted, locName, PlaceWhenArrived(player, target, loc, proxy, k)));
        }
    }

    private static CaveKind? KindOf(Location loc, string locName)
    {
        DungeonGenerator gen = Generator(loc);
        string genName = gen != null ? Utils.GetPrefabName(gen.gameObject) : "";
        CaveKind? kind = CaveEntryRules.KindOf(locName, genName);
        ModLog.Verbose($"CaveEntryPlacer.KindOf: {locName}, generator '{genName}', returns " +
                       (kind.HasValue ? kind.Value.ToString() : "none"));
        return kind;
    }

    private static void Fill(bool granted, string locName, IEnumerator placing)
    {
        ModLog.Decision("cave fill", granted ? "this client fills the cave" : "another player filled it first",
            locName);
        if (granted && Plugin.Instance != null)
        {
            Plugin.Instance.StartCoroutine(placing);
        }
    }

    private static IEnumerator PlaceWhenArrived(Player player, Vector3 target, Location loc, ZNetView proxy,
        CaveKind kind)
    {
        float waited = 0f;
        while (waited < MaxWaitSeconds && player != null && !HasArrived(player, target))
        {
            waited += Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(SettleSeconds);
        Physics.SyncTransforms();
        try
        {
            if (loc != null && proxy != null && proxy.IsValid())
            {
                PlaceNow(loc, target, proxy.GetZDO().GetInt(ZDOVars.s_seed), kind);
            }
            else
            {
                ModLog.Warn("CaveEntryPlacer: the cave unloaded before placing (waited " + waited.ToString("0.0") +
                            " s)");
            }
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("CaveEntryPlacer: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().FullName + " while placing guano: " + e.Message +
                        " - skipped (the cave stays marked as filled)" + "\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("CaveEntryPlacer: " + e.GetType().FullName + " while placing guano: " + e.Message +
                        " - skipped (the cave stays marked as filled)" + "\n" + e.StackTrace);
        }
    }

    private static bool HasArrived(Player player, Vector3 target)
    {
        float distance = Vector3.Distance(player.transform.position, target);
        bool arrived = !player.IsTeleporting() && distance <= ArriveDistance;
        if (RuleLog.Due("CaveEntryPlacer.HasArrived", RuleLog.StatusSeconds))
        {
            ModLog.Every("CaveEntryPlacer.HasArrived", RuleLog.StatusSeconds,
                $"CaveEntryPlacer.HasArrived: {distance:0} m to go, returns {arrived}");
        }

        return arrived;
    }

    private static void PlaceNow(Location loc, Vector3 target, int seed, CaveKind kind)
    {
        List<Vector3> spots = Spots(loc, target);
        int count = GuanoPlacer.Place(kind, spots, seed, out int planned);
        string locName = Utils.GetPrefabName(loc.gameObject);
        Stats.Record(planned, count);
        ModLog.Check("cave guano placed of planned (" + locName + ")", count, planned, 0f, "deposits");
        ModLog.Decision("cave guano on entry", count + " deposit(s)",
            $"{locName} {kind}, seed {seed}, {spots.Count} spots, arrival point {target:0}");
    }

    // m_generator is empty on a spawned copy of a crypt (seen in run entry4), so the generator is also looked for among
    // the children.
    private static DungeonGenerator Generator(Location loc)
    {
        DungeonGenerator gen = loc != null ? loc.m_generator : null;
        if (gen == null && loc != null)
        {
            gen = loc.GetComponentInChildren<DungeonGenerator>(true);
        }

        ModLog.Verbose($"CaveEntryPlacer.Generator: location {loc != null}, returns a generator {gen != null}");
        return gen;
    }

    // Rooms of a generated dungeon, the fixed room pieces under a Troll cave's Interior, or else every Room within the
    // interior radius of the arrival point (crypt rooms are not always children of the location: 0 spots in run
    // entry4).
    private static List<Vector3> Spots(Location loc, Vector3 target)
    {
        List<Vector3> spots = GeneratedRooms(Generator(loc));
        if (spots.Count == 0)
        {
            spots = RoomPieces(loc.m_interiorTransform != null
                ? loc.m_interiorTransform
                : loc.transform.Find("Interior"));
        }

        if (spots.Count == 0)
        {
            spots = RoomsNear(target, Mathf.Max(loc.m_interiorRadius, SmallestInterior) + InteriorMargin);
        }

        ModLog.Verbose($"CaveEntryPlacer.Spots: returns {spots.Count} spot(s)");
        return spots;
    }

    private static List<Vector3> GeneratedRooms(DungeonGenerator gen)
    {
        List<Vector3> spots = gen != null
            ? gen.GetComponentsInChildren<Room>().Select(room => room.transform.position).ToList()
            : new List<Vector3>();
        ModLog.Verbose($"CaveEntryPlacer.GeneratedRooms: generator {gen != null}, returns {spots.Count} room(s)");
        return spots;
    }

    private static List<Vector3> RoomPieces(Transform interior)
    {
        List<Vector3> spots = interior != null
            ? interior.GetComponentsInChildren<Transform>().Where(IsRoomPiece).Select(t => t.position).ToList()
            : new List<Vector3>();
        ModLog.Verbose($"CaveEntryPlacer.RoomPieces: interior {interior != null}, returns {spots.Count} piece(s)");
        return spots;
    }

    private static bool IsRoomPiece(Transform t)
    {
        bool isPiece = t.name.StartsWith("room", StringComparison.Ordinal) ||
                       (t.parent != null && t.parent.name.StartsWith("room", StringComparison.Ordinal));
        if (RuleLog.Due("CaveEntryPlacer.IsRoomPiece", RuleLog.StatusSeconds))
        {
            ModLog.Every("CaveEntryPlacer.IsRoomPiece", RuleLog.StatusSeconds,
                $"CaveEntryPlacer.IsRoomPiece: {t.name}, returns {isPiece}");
        }

        return isPiece;
    }

    private static List<Vector3> RoomsNear(Vector3 target, float radius)
    {
        List<Vector3> spots = Object.FindObjectsByType<Room>(FindObjectsSortMode.None)
            .Select(room => room.transform.position).Where(at => Vector3.Distance(at, target) <= radius).ToList();
        ModLog.Verbose($"CaveEntryPlacer.RoomsNear: within {radius:0} m of the arrival point, returns {spots.Count}");
        return spots;
    }

    /// <summary>Totals since the game started (read by the TestLab hook; nothing in the mod depends on them).</summary>
    internal static class Stats
    {
        internal static int Filled { get; private set; }
        internal static int Planned { get; private set; }
        internal static int Placed { get; private set; }

        internal static void Record(int planned, int placed)
        {
            if (RuleLog.Due("Stats.Record", RuleLog.StatusSeconds))
            {
                ModLog.Every("Stats.Record", RuleLog.StatusSeconds,
                    $"Stats.Record: planned={RuleLog.Shown(planned)}, placed={RuleLog.Shown(placed)}");
            }

            Filled++;
            Planned += planned;
            Placed += placed;
        }

        internal static string Text()
        {
            string textResult = "filled " + Filled + ", planned " + Planned + ", placed " + Placed;
            if (RuleLog.Due("Stats.Text:5", RuleLog.StatusSeconds))
            {
                ModLog.Every("Stats.Text:5", RuleLog.StatusSeconds, $"Stats.Text: returns {RuleLog.Shown(textResult)}");
            }

            return textResult;
        }
    }
}
