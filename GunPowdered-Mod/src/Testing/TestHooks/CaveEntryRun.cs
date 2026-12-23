// CaveEntryRun.cs - TestLab helper for D-033: visits the REAL caves of the lab world (SpotsFor, user ...

// kydl:read-only-observer - test-only: the local player is moved to cave entrances and uses them like a player would

using System.Collections;
using GunPowdered.Bootstrap;
using GunPowdered.Core;
using GunPowdered.Features.Guano.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     TestLab helper for D-033: visits the REAL caves of the lab world (SpotsFor, user 2026-11-23: no generated caves
///     in tests), walks the player to each cave's ground entrance and uses it through Teleport.Interact - the same path
///     a player takes - so CaveEntryPatch places the guano on arrival. The player is moved with the game's own
///     long-distance teleport, which waits until the area has loaded (setting the position directly into an unloaded
///     area made the player fall through and be respawned: run entry2, 2026-11-18). Every step is logged.
/// </summary>
internal static class CaveEntryRun
{
    private const float ArriveHeight = 3f;
    private const float SlowPollSeconds = 0.5f;
    private const float EntranceDistance = 1.5f;
    private const float PollSeconds = 0.25f;
    private const float DungeonHeight = 3000f;

    private const float WaitLocation = 20f,
        WaitFill = 25f,
        WaitBack = 3f,
        WaitTeleport = 30f,
        WaitPlayer = 60f,
        Cooldown = 2.2f;

    private static int _count,
        _spawned,
        _withEntrance,
        _entered,
        _filledBefore,
        _plannedAtStart,
        _placedAtStart,
        _filledAtStart;

    private static string _name = "";

    internal static int Left { get; private set; }

    /// <summary>
    ///     The arena step forgets the last cave run (a18g16-1: meta-cave-verdict-fails read an earlier test's "ok" in a
    ///     full run). Not while one runs.
    /// </summary>
    internal static void Forget()
    {
        if (Left > 0)
        {
            ModLog.Verbose("CaveEntryRun.Forget: a run is still going - kept");
            return;
        }

        _count = 0;
        _spawned = 0;
        _withEntrance = 0;
        _entered = 0;
        _filledBefore = 0;
        _name = "";
        ModLog.Verbose("CaveEntryRun.Forget: last cave run forgotten");
    }

    internal static string Result()
    {
        return _name + ": caves " + _spawned + ", entrance " + _withEntrance + ", entered " + _entered + " of " +
               _withEntrance + ", filled earlier " + _filledBefore + ", " + CaveEntryPlacer.Stats.Text();
    }

    /// <summary>
    ///     "ok" when the last run generated every cave, found and used every entrance, every cave has its guano (filled
    ///     now, or already marked filled in this world by an earlier test - a18g16-1: deposits-stay-put had filled 3 of
    ///     the 8 mountain caves, the mod rightly does not fill a cave twice) and every planned deposit was placed;
    ///     otherwise "bad: " and the first thing that is wrong. (A plain text the lab compares with expect: a check
    ///     step ignored regex, run entry1.)
    /// </summary>
    internal static string Verdict()
    {
        int planned = CaveEntryPlacer.Stats.Planned - _plannedAtStart,
            placed = CaveEntryPlacer.Stats.Placed - _placedAtStart,
            filled = CaveEntryPlacer.Stats.Filled - _filledAtStart;
        string why;
        if (_count == 0)
        {
            why = "no cave run yet";
        }
        else if (Left > 0)
        {
            why = "still running, " + Left + " left";
        }
        else if (_spawned < _count)
        {
            why = "location found at " + _spawned + " of " + _count + " known spots";
        }
        else if (_withEntrance < _count)
        {
            why = "entrance found in " + _withEntrance + " of " + _count + " caves";
        }
        else if (_entered < _count)
        {
            why = "entrance used in " + _entered + " of " + _count + " caves";
        }
        else if (filled + _filledBefore < _count)
        {
            why = "guano placement ran in " + filled + " of " + _count + " caves (" + _filledBefore
                + " filled earlier)";
        }
        else if (placed < planned)
        {
            why = "placed " + placed + " of " + planned + " planned deposits";
        }
        else
        {
            why = "";
        }

        string verdict = why.Length == 0 ? "ok" : "bad: " + why;
        ModLog.Verbose("CaveEntryRun: verdict " + verdict + " (" + Result() + ", this run filled " + filled +
                       ", planned " + planned + ", placed " + placed + ")");
        return verdict;
    }

    internal static string Start(string name, int count)
    {
        if (RuleLog.Due("CaveEntryRun.Start", RuleLog.StatusSeconds))
        {
            ModLog.Every("CaveEntryRun.Start", RuleLog.StatusSeconds,
                $"CaveEntryRun.Start(name={name}, count={count})");
        }

        if (Left > 0)
        {
            return "FAIL: a cave run is still going (" + Left + " left)";
        }

        Left = count;
        _count = count;
        _spawned = 0;
        _withEntrance = 0;
        _entered = 0;
        _filledBefore = 0;
        _name = name;
        _plannedAtStart = CaveEntryPlacer.Stats.Planned;
        _placedAtStart = CaveEntryPlacer.Stats.Placed;
        _filledAtStart = CaveEntryPlacer.Stats.Filled;
        Plugin.Instance.StartCoroutine(Run(name, count));
        string startResult = "started " + count;
        if (RuleLog.Due("CaveEntryRun.Start:63", RuleLog.StatusSeconds))
        {
            ModLog.Every("CaveEntryRun.Start:63", RuleLog.StatusSeconds,
                $"CaveEntryRun.Start: returns {startResult} (line 63)");
        }

        return startResult;
    }

    /// <summary>
    ///     The real caves of the lab world (seed TestWorld, user 2026-11-23, checked by survey-world-spots a18spots2;
    ///     Claude\shared\TestLab\templates\README.md "Known spots"): the run visits these instead of generating caves
    ///     next to the arena spot, whose place moved with the lab start (a17/a18: a generated crypt on a hill had no
    ///     entrance, 7 of 8). Same caves every run. Position = the location's own position (x, ground y, z).
    /// </summary>
    internal static Vector3[] SpotsFor(string name)
    {
        return name.StartsWith("TrollCave") ? new[]
            {
                new Vector3(-2169, 37, -2883), new Vector3(-1913, 46, -3142), new Vector3(-2172, 54, -3261),
                new Vector3(-1657, 37, -3330),
                new Vector3(-1157, 35, -4860), new Vector3(133, 41, -3646), new Vector3(1032, 33, -1145),
                new Vector3(-261, 55, -827)
            }
            : name.StartsWith("Crypt") ? new[]
            {
                new Vector3(-575, 31, 323), new Vector3(-770, 33, 117), new Vector3(-1090, 48, 327),
                new Vector3(2299, 54, 5374), // #3 Hildir_crypt
                new Vector3(-1015, 50, 67), new Vector3(-1082, 44, -71), new Vector3(-1223, 50, 118),
                new Vector3(-1410, 58, 201)
            }
            : name.StartsWith("MountainCave") ? new[]
            {
                new Vector3(-1216, 132, 960), new Vector3(-1408, 315, 960),
                new Vector3(-1344, 270, 832), // #2 Hildir_cave
                new Vector3(-1344, 236, 768), new Vector3(-1408, 130, 1216), new Vector3(-1600, 226, 768),
                new Vector3(-1728, 132, 896), new Vector3(-1472, 146, 384)
            }
            : new Vector3[0];
    }

    private static IEnumerator Run(string name, int count)
    {
        Vector3[] spots = SpotsFor(name);
        for (int i = 0; i < count; i++)
        {
            string tag = name + " #" + i;
            bool known = i < spots.Length;
            Vector3 pos = known ? spots[i] : Vector3.zero;
            if (known)
            {
                yield return TravelTo(tag + " spot", pos + Vector3.up * ArriveHeight);
            }

            Teleport entrance = null;
            float waited = 0f;
            while (known && entrance == null && waited < WaitLocation)
            {
                entrance = Entrance(pos);
                if (entrance == null)
                {
                    waited += SlowPollSeconds;
                    yield return new WaitForSeconds(0.5f);
                }
            }

            Location loc = known ? Location.GetLocation(pos, false) : null;
            if (loc != null)
            {
                _spawned++;
            }

            ModLog.Verbose("CaveEntryRun: " + tag + " at " + pos.ToString("0") + (known ? "" : " (no known spot)") +
                           ": location " + (loc != null ? loc.name : "none")
                           + ", entrance " + (entrance != null ? entrance.transform.position.ToString("0") : "none") +
                           " after " + waited.ToString("0.0") + " s");
            if (entrance != null)
            {
                _withEntrance++;
                yield return UseEntrance(tag, entrance, loc);
            }

            TestArena.MovePlayer();
            yield return new WaitForSeconds(WaitBack);
            Left = count - i - 1;
        }

        ModLog.Verbose("CaveEntryRun: done - " + Result());
        Left = 0;
    }

    private static IEnumerator UseEntrance(string tag, Teleport entrance, Location loc)
    {
        int filledBefore = CaveEntryPlacer.Stats.Filled;
        ZNetView proxy = loc != null ? loc.GetComponentInParent<ZNetView>() : null;
        CaveClaim claim = proxy != null ? proxy.GetComponent<CaveClaim>() : null;
        bool earlier = claim != null && claim.Placed;
        _filledBefore += earlier ? 1 : 0;
        yield return TravelTo(tag + " entrance", entrance.transform.position
            + entrance.transform.forward * EntranceDistance);
        yield return WaitReady(WaitTeleport);
        Player p = Player.m_localPlayer;
        bool used = p != null && entrance.Interact(p, false, false);
        _entered += used ? 1 : 0;
        float waited = 0f;

        // a cave filled earlier is not filled again: only a short stay inside
        float wait = earlier ? WaitBack : WaitFill;
        while (used && waited < wait && (earlier || CaveEntryPlacer.Stats.Filled == filledBefore))
        {
            waited += PollSeconds;
            yield return new WaitForSeconds(0.25f);
        }

        ModLog.Verbose($"CaveEntryRun: {tag} entrance used {used}, filled earlier {earlier}, filled now " +
                       $"{CaveEntryPlacer.Stats.Filled > filledBefore} after {waited:0.0} s, player at " +
                       $"{PlayerPlace()}");
    }

    private static string PlayerPlace()
    {
        Player p = Player.m_localPlayer;
        string place = p != null ? p.transform.position.ToString("0") : "-";
        ModLog.Verbose($"CaveEntryRun.PlayerPlace: returns {place}");
        return place;
    }

    /// <summary>Waits until the player is there and the game takes a new teleport.</summary>
    private static IEnumerator WaitReady(float longest)
    {
        float waited = 0f;
        while (!IsReady() && waited < longest)
        {
            waited += PollSeconds;
            yield return new WaitForSeconds(0.25f);
        }

        ModLog.Verbose($"CaveEntryRun.WaitReady: waited {waited:0.0} s, ready {IsReady()}, player at {PlayerPlace()}");
    }

    private static bool IsReady()
    {
        Player p = Player.m_localPlayer;
        bool ready = p != null && !p.IsTeleporting() && CooldownOf(p) >= Cooldown;
        if (RuleLog.Due("CaveEntryRun.IsReady", RuleLog.StatusSeconds))
        {
            ModLog.Every("CaveEntryRun.IsReady", RuleLog.StatusSeconds,
                $"CaveEntryRun.IsReady: player {p != null}, returns {ready}");
        }

        return ready;
    }

    // The game's own teleport: it waits until the target area is loaded and has a floor. Waits for a player to exist
    // first (after a respawn).
    internal static IEnumerator TravelTo(string what, Vector3 to)
    {
        yield return WaitReady(WaitPlayer);
        Player p = Player.m_localPlayer;
        bool asked = p != null && p.TeleportTo(to, p.transform.rotation, true);
        float travel = 0f;
        while (asked && p != null && p.IsTeleporting() && travel < WaitTeleport)
        {
            travel += PollSeconds;
            yield return new WaitForSeconds(0.25f);
        }

        ModLog.Verbose($"CaveEntryRun: travel to {what} {to:0}: teleport asked {asked}, took {travel:0.0} s, now at " +
                       PlayerPlace());
    }

    private static float CooldownOf(Player p)
    {
        if (RuleLog.Due("CaveEntryRun.CooldownOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("CaveEntryRun.CooldownOf", RuleLog.StatusSeconds, $"CaveEntryRun.CooldownOf(p={p})");
        }

        object v = AccessTools.Field(typeof(Player), "m_teleportCooldown")?.GetValue(p);
        float cooldownOf = v is float f ? f : 0f;
        if (RuleLog.Due("CaveEntryRun.CooldownOf:150", RuleLog.StatusSeconds))
        {
            ModLog.Every("CaveEntryRun.CooldownOf:150", RuleLog.StatusSeconds,
                $"CaveEntryRun.CooldownOf: returns {cooldownOf} (line 150)");
        }

        return cooldownOf;
    }

    // The ground entrance of the cave at that spot: a Teleport whose target point is in the interior band (~5000 m up).
    private static Teleport Entrance(Vector3 pos)
    {
        if (RuleLog.Due("CaveEntryRun.Entrance", RuleLog.StatusSeconds))
        {
            ModLog.Every("CaveEntryRun.Entrance", RuleLog.StatusSeconds, $"CaveEntryRun.Entrance(pos={pos})");
        }

        var loc = Location.GetLocation(pos, false);
        if (loc == null)
        {
            if (RuleLog.Due("CaveEntryRun.Entrance:158", RuleLog.StatusSeconds))
            {
                ModLog.Every("CaveEntryRun.Entrance:158", RuleLog.StatusSeconds,
                    "CaveEntryRun.Entrance: returns null because loc == null (line 158)");
            }

            return null;
        }

        foreach (Teleport t in loc.GetComponentsInChildren<Teleport>())
        {
            if (t.m_targetPoint != null && t.transform.position.y < DungeonHeight &&
                t.m_targetPoint.transform.position.y > DungeonHeight)
            {
                Teleport entranceResult = t;
                if (RuleLog.Due("CaveEntryRun.Entrance:160", RuleLog.StatusSeconds))
                {
                    ModLog.Every("CaveEntryRun.Entrance:160", RuleLog.StatusSeconds,
                        $"CaveEntryRun.Entrance: returns {entranceResult} because t.m_targetPoint != null && " +
                            $"t.transform.position.y < 3000f && t.m_targetPoint.transform.position.y > 3000f (line " +
                            $"160)");
                }

                return entranceResult;
            }
        }

        if (RuleLog.Due("CaveEntryRun.Entrance:161", RuleLog.StatusSeconds))
        {
            ModLog.Every("CaveEntryRun.Entrance:161", RuleLog.StatusSeconds,
                "CaveEntryRun.Entrance: returns null (line 161)");
        }

        return null;
    }
}
