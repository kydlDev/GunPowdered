// ModTestHooks.cs - DrakesTestLab hooks (spec 8.7) for the suite in tests/TestLab/suites/GunPowdered. A ...

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using GunPowdered.Bootstrap;
using GunPowdered.Core;
using GunPowdered.Features.Example.Infrastructure;
using GunPowdered.Features.Musket.Infrastructure;
using GunPowdered.Presentation.Hub.Commands;
using GunPowdered.Presentation.Hub.Registration;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks (spec 8.7) for the suite in tests/TestLab/suites/GunPowdered. A hook is a static method with
///     [TestHook("name")]; DrakesTestLab finds it by the attribute's NAME (the mod has no reference to DrakesTestLab;
///     TestHookAttribute comes from KydlCore.dll: KydlCore.Common.TestHookAttribute,
///     KydlCore\KydlCore-Mod\src\Shared\Common\TestLabSupport.cs). Names start with "GunPowdered." so two mods never
///     clash. Hooks call the REAL code paths (the command dispatcher, the feature registry), never a copy of a rule.
///     Only add a hook where a normal player action or a built-in check cannot reach the behaviour. Reads return short
///     values a suite compares with expect / contains / notContains / regex (NOT min / max: a `do: hook` step silently
///     ignores them, PROJECT_RULES 21 - numeric limits go into `wait until`, a `check` step or `asserts`). A hook that
///     returns false for a reason logs that reason (throttled, ModLog.IsDue): lessons\DIAGNOSTIC_LOGGING.md section 3.
/// </summary>
internal static partial class ModTestHooks
{
    private const double ArenaSeconds = 10.0;
    private const double ArenaTolerance = 20.0;
    private const float RayStartHeight = 5f;
    private const float RayLength = 20f;
    private const float DropMetres = 80f;

    /// <summary>Longest time (s) the player is held on the arena spot while the ground loads (user 2026-11-28: 15
    /// s).</summary>
    internal const float HoldSeconds = 15f;

    private const float GroundTolerance = 0.3f;

    /// <summary>
    ///     How far (m) the ground under the player may be from the arena spot's own level (a20ash1: the unlevelled
    ///     world was 9 m lower).
    /// </summary>
    private const float LevelTolerance = 0.5f;

    /// <summary>
    ///     User 2026-11-23 ("is the test done consistently on same seed? if not, then we should"): the world is the
    ///     same every run (baked template KydlFlat), but UnityEngine.Random (creature AI wander / idle timers, drop
    ///     rolls) was not seeded. Every test re-seeds it in its first step, so a test starts from the same random
    ///     numbers whatever ran before it. Frame timing still varies, so this narrows the spread; it does not make a
    ///     run exact.
    /// </summary>
    internal const int RandomSeed = 20261123;

    /// <summary>
    ///     User 2026-11-23 ("test cleanup does also removes any spawners created by the previous tests"): every
    ///     creature spawner (CreatureSpawner) and spawn area (SpawnArea, e.g. a bone pile) loaded within
    ///     <see cref="SpawnerMetres" /> of the player is destroyed with its networked object. The baked world has none
    ///     within 360 m of the lab start (templates README), so anything found here was left by a test (a generated
    ///     cave / crypt, a spawned pile). Expected outcome: the number destroyed.
    /// </summary>
    private const float SpawnerMetres = 300f;

    private static float _arenaPlacedAt;
    private static bool _arenaGroundReported;

    private static int _spawnLeft;

    /// Every test starts here (MIGRATION_DECISIONS C26, lessons TESTLAB_PLAYBOOK): the player on the open arena spot 70
    /// m from the lab start, facing +z, god mode on.
    [TestHook("GunPowdered.arena")]
    private static string Arena()
    {
        // D-175: KydlCore's terrain restore keys the template by zone and rebuilds the heightmaps itself, so nothing
        // terrain-related is done here.
        string moved = TestArena.MovePlayer();
        _arenaPlacedAt = Time.realtimeSinceStartup;
        _arenaGroundReported = false;
        string held = HoldForGround();
        string cleaned = CleanArena();
        Random.InitState(RandomSeed);
        string s = moved + "; " + held + "; " + cleaned + "; random seed " + RandomSeed + "; " +
                   GroundCheck(out bool _);
        ModLog.Info("ModTestHooks.Arena: returns " + s);
        return s;
    }

    /// <summary>
    ///     a19full-1 (03:24, 03:38): the arena step teleports the player back from a far trip (spot visits, cave runs)
    ///     in ONE frame, but the arena zones load over the next frames (heightmap first, collider and TerrainComp
    ///     after): the ground check in the same frame read 44 m (the unlevelled world) and "no hit" 6 m ahead although
    ///     nothing was wrong. The check is its own step now: a `wait until` on this hook right after the arena step
    ///     (timeout 15 s) passes as soon as the ground is level and fails with the last reading when it never gets
    ///     there. Expected outcome: "ground flat: ground y ..." or "ground NOT flat: ...".
    /// </summary>
    [TestHook("GunPowdered.arenaGround")]
    private static string ArenaGround()
    {
        string ground = GroundCheck(out bool flat);
        float since = Time.realtimeSinceStartup - _arenaPlacedAt;
        string s = (flat ? "ground flat: " : "ground NOT flat: ") + ground + $" ({since:0.0} s after the arena step)";
        // a37 (a20ash / q7fixgp mobilecannon-fire-spread): the levelled arena ground arrives 7-15.5 s after a far trip
        // (the zones load time-sliced), so the arrival time itself is logged ONCE per arena step at Info (a CHECK that
        // warns above 30 s = a real loading problem, not the usual wait).
        if (flat && !_arenaGroundReported && _arenaPlacedAt > 0f)
        {
            _arenaGroundReported = true;
            ModLog.Info($"ModTestHooks.ArenaGround: the arena ground was level {since:0.0} s after the arena step");
            ModLog.Check("TestArena: seconds until the arena ground was level", since, ArenaSeconds, ArenaTolerance,
                "s");
        }

        ModLog.Verbose("ModTestHooks.ArenaGround: returns " + s);
        return s;
    }

    /// <summary>
    ///     User 2026-11-28 (q2gunp1 mobilecannon-ash): the arena step puts the player on the spot at once, but the
    ///     zone's ground arrives seconds later - the player stood on nothing, fell to y -18 and was gone for 9 s. For
    ///     at most <see cref="HoldSeconds" /> the player is therefore put back on the spot every physics step (velocity
    ///     zero) until the ground check passes. Expected outcome: "player held on the spot until the ground is level
    ///     (max 15 s)" or why not.
    /// </summary>
    private static string HoldForGround()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("ModTestHooks.HoldForGround()");
        }

        Player p = Player.m_localPlayer;
        Rigidbody body = p == null ? null : p.GetComponent<Rigidbody>();
        if (body == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("ModTestHooks.HoldForGround: returns \"no hold\" because there is no player or body");
            }

            return "no hold (no player)";
        }

        p.StartCoroutine(HoldLoop(p, body, TestArena.Spot));
        string r = $"player held on the spot until the ground is level (max {HoldSeconds:0} s)";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("ModTestHooks.HoldForGround: returns " + r);
        }

        return r;
    }

    private static IEnumerator HoldLoop(Player p, Rigidbody body, Vector3 spot)
    {
        float until = Time.realtimeSinceStartup + HoldSeconds, start = Time.realtimeSinceStartup;
        bool flat = false;
        while (p != null && body != null && Time.realtimeSinceStartup < until)
        {
            GroundCheck(out flat);
            if (flat)
            {
                ModLog.Verbose("ModTestHooks.HoldLoop: the ground is level - stops holding the player");
                break;
            }

            body.linearVelocity = Vector3.zero;
            body.position = spot;
            yield return new WaitForFixedUpdate();
        }

        ModLog.Info(
            $"ModTestHooks.HoldLoop: player released after {Time.realtimeSinceStartup - start:0.0} s, ground level " +
                $"{flat}");
    }

    /// <summary>
    ///     User 2026-11-28: a test that follows a lava test starts with this check in a `wait until`: the local player
    ///     exists and is not dead (after a death the game respawns it seconds later). Expected outcome: "player alive"
    ///     or "no player" / "player dead".
    /// </summary>
    [TestHook("GunPowdered.playerAlive")]
    private static string PlayerAlive()
    {
        Player p = Player.m_localPlayer;
        string s;
        if (p == null)
        {
            s = "no player";
        }
        else if (p.IsDead())
        {
            s = "player dead";
        }
        else
        {
            s = "player alive";
        }

        if (RuleLog.Due("ModTestHooks.PlayerAlive", RuleLog.StatusSeconds))
        {
            ModLog.Every("ModTestHooks.PlayerAlive", RuleLog.StatusSeconds, "ModTestHooks.PlayerAlive: returns " + s);
        }

        return s;
    }

    /// <summary>
    ///     a18g16b / a18g16d-2 / a18kneel2-3: after the relog tests the arena ground was no longer level -
    ///     visual-dynamite-kneel stood 1.6 m low and found no ground 6 m ahead (or a step up). The arena step now
    ///     checks the ground where the player stands and 6 m ahead (where the tests put things), both from the
    ///     heightmap and with a ray (a missing ground collider shows as "no hit"), so a test that leaves the arena
    ///     broken is caught by the NEXT test's first step instead of a later, unrelated one. Expected outcome: "ground
    ///     y A here, B 6 m ahead (ray A', B')" and flat = all within 0.3 m.
    /// </summary>
    private static string GroundCheck(out bool flat)
    {
        Player p = Player.m_localPlayer;

        // q2gunp1: no player used to count as "flat" - the ground wait passed while the player was dead and the next
        // hook found no player. Not checked = not flat.
        flat = false;
        string answer = "ground not checked (" + (p == null ? "no player" : "player dead") + ")";
        if (p != null && !p.IsDead())
        {
            // a20ash1 rep05 / rep07: back from the Ashlands the arena zone first showed the unlevelled world (44 m,
            // flat too) and the lab's levelled terrain (53 m) came ~7 s later - it pushed the cannon up 24 m, broke the
            // wall and pushed the player through the ground. Flat is not enough: the ground must also be at the level
            // the arena spot was chosen at (TestArena.Spot.y is that ground + 0.2 m).
            Vector3 here = p.transform.position, ahead = here + Vector3.forward * 6f;
            float h0 = Heightmap.GetHeight(here, out float a) ? a : float.NaN;
            float h6 = Heightmap.GetHeight(ahead, out float b) ? b : float.NaN;
            float r0 = Ray(here), r6 = Ray(ahead);
            float level = TestArena.Spot == default ? r0 : TestArena.Spot.y - 0.2f;
            flat = Near(r0, level, LevelTolerance) && Near(h0, h6, GroundTolerance) && Near(r0, h0, GroundTolerance) &&
                   Near(r6, h6, GroundTolerance);
            answer =
                $"ground y {h0:0.00} here, {h6:0.00} 6 m ahead (ray {r0:0.00}, {r6:0.00}), arena level {level:0.00}";
        }

        if (RuleLog.Due("ModTestHooks.GroundCheck", RuleLog.StatusSeconds))
        {
            ModLog.Every("ModTestHooks.GroundCheck", RuleLog.StatusSeconds,
                $"ModTestHooks.GroundCheck: flat {flat}, returns {answer}");
        }

        return answer;
    }

    /// <summary>False also when one of the two was not found (NaN).</summary>
    private static bool Near(float one, float other, float tolerance)
    {
        bool near = Mathf.Abs(one - other) <= tolerance;
        ModLog.Verbose($"ModTestHooks.Near: {one:0.00} and {other:0.00}, returns {near}");
        return near;
    }

    private static float Ray(Vector3 at)
    {
        return Physics.Raycast(at + Vector3.up * RayStartHeight, Vector3.down,
            out RaycastHit hit, RayLength, LayerMask.GetMask("terrain"),
            QueryTriggerInteraction.Ignore)
            ? hit.point.y
            : float.NaN;
    }

    /// <summary>
    ///     User 2026-11-23 ("did I not already say that first steps have to be clean arena?"): the first step of every
    ///     test leaves nothing of an earlier test behind - items lying on the ground within 80 m (lab a17full3: a Wood
    ///     dropped by a broken tree lay next to the Mobile Cannon), ghost mode (dynamite-alerts-mobs switches it on and
    ///     off; a failure in between left it on) and the musket test switches. Expected outcome: "cleaned N item(s),
    ///     ...".
    /// </summary>
    private static string CleanArena()
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            ModLog.Verbose("ModTestHooks.CleanArena: no player - returns why");
            return "no player to clean around";
        }

        int items = 0;
        foreach (ItemDrop drop in Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None))
        {
            if (drop == null || Vector3.Distance(drop.transform.position, p.transform.position) > DropMetres)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "ModTestHooks.CleanArena: skips to the next item (continue) because drop == null || " +
                            "UnityEngine.Vector3.Distance(drop.transform.position, p.transform.position) > 80f (line " +
                            "98)");
                }

                continue;
            }

            ZNetView nv = drop.GetComponent<ZNetView>();
            if (nv == null || !nv.IsValid())
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "ModTestHooks.CleanArena: skips to the next item (continue) because nv == null || " +
                            "!nv.IsValid() (line 100)");
                }

                continue;
            } // a model in a hand or a prefab, not an item on the ground

            nv.ClaimOwnership();
            ZNetScene.instance.Destroy(drop.gameObject);
            items++;
        }

        int spawners =
            CleanSpawners(p.transform
                .position); // creatures: KydlCore TestWorldCleanup (inside TestArena.MovePlayer) already removes them
        string plain = PlainPlayer(p);
        TowEndTestHooks.ForgetDropSpot();
        PersistTestHooks.Forget();
        CaveEntryRun.Forget();
        SpawnBlock.Disarm(); // D-185: a test that armed it and failed must not leave the game's spawns off
        MusketRig.TestSpeed = -1f;
        MusketRig.TraceFrames = 0;
        string s = "cleaned " + items + " item(s) on the ground, " + spawners + " spawner(s)" + plain +
                   ", musket test switches off";
        ModLog.Verbose("ModTestHooks.CleanArena: returns " + s);
        return s;
    }

    private static int CleanSpawners(Vector3 at)
    {
        var seen = new HashSet<ZNetView>();
        foreach (CreatureSpawner c in Object.FindObjectsByType<CreatureSpawner>(FindObjectsSortMode.None))
        {
            Mark(c, at, seen);
        }

        foreach (SpawnArea a in Object.FindObjectsByType<SpawnArea>(FindObjectsSortMode.None))
        {
            Mark(a, at, seen);
        }

        foreach (ZNetView nv in seen)
        {
            ModLog.Verbose("ModTestHooks.CleanSpawners: destroys " + nv.name + " at " +
                           nv.transform.position.ToString("0"));
            nv.ClaimOwnership();
            ZNetScene.instance.Destroy(nv.gameObject);
        }

        int cleanSpawners = seen.Count;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.CleanSpawners: returns {cleanSpawners} (line 136)");
        }

        return cleanSpawners;
    }

    private static void Mark(Component c, Vector3 at, HashSet<ZNetView> seen)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.Mark(c={c}, at={at}, seen={seen})");
        }

        if (c == null || Vector3.Distance(c.transform.position, at) > SpawnerMetres)
        {
            return;
        }

        ZNetView nv = c.GetComponentInParent<ZNetView>();
        if (nv != null && nv.IsValid())
        {
            seen.Add(nv);
        }
    }

    /// <summary>
    ///     T-030 (user 2026-11-23 03:20: "remove ghost from player and fly mode before the explosion"): a ghost player
    ///     is still the Brute's target ("target Human") but cannot be seen or reached. Expected outcome: always "ghost
    ///     off, fly off" (what was switched is logged).
    /// </summary>
    [TestHook("GunPowdered.playerPlain")]
    private static string PlayerPlain()
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            ModLog.Verbose("ModTestHooks.PlayerPlain: no player - returns why");
            return "no player";
        }

        string was = PlainPlayer(p);
        ModLog.Info("ModTestHooks.PlayerPlain: ghost off, fly off (switched:" + (was.Length > 0 ? was : " nothing") +
                    ")");
        return "ghost off, fly off";
    }

    /// Switches ghost mode and debug fly off. Returns ", ghost mode off" / ", fly mode off" for what it switched, ""
    /// when nothing was on.
    private static string PlainPlayer(Player p)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.PlainPlayer(p={p})");
        }

        string s = "";
        if (p.InGhostMode())
        {
            p.SetGhostMode(false);
            s += ", ghost mode off";
        }

        if (p.InDebugFlyMode())
        {
            p.ToggleDebugFly();
            s += ", fly mode off";
        }

        string plainPlayer = s;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.PlainPlayer: returns {plainPlayer} (line 168)");
        }

        return plainPlayer;
    }

    /// All Startup_* / World_* checks of InGameTests (the ones Kydl.GameProbe runs): "PASS: ..." or "FAIL: ...".
    [TestHook("GunPowdered.selftest")]
    private static string SelfTest()
    {
        return TestLabSupport.RunInGameTests(typeof(InGameTests));
    }

    /// Is the feature running (FeatureRegistry state after its Enable switches)?
    [TestHook("GunPowdered.featureRunning")]
    private static bool FeatureRunning(string id)
    {
        return ModInstaller.Current != null && ModInstaller.Current.Features.IsRunning(id);
    }

    /// Is the example tab registered in the KY hub right now (no stale tab after the feature stops)?
    [TestHook("GunPowdered.exampleTab")]
    private static bool ExampleTab()
    {
        return KyHub.HasTab(Plugin.ModGuid, HubTabs.ExampleId);
    }
}
