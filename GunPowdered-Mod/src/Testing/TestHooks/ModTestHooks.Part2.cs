// ModTestHooks.Part2.cs - more members of ModTestHooks (class split: no class over 500 lines)

using System.Linq;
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

internal static partial class ModTestHooks
{
    private const int FirstNumber = 1000;
    private const float RowStart = -3000f;
    private const float RowStep = 300f;
    private const float RowHeight = 5000f;
    private const float RowDepth = 3000f;
    private const float ArriveHeight = 3f;

    /// EXAMPLE: the same path as the hub slider (dispatcher -> handler -> rules -> executor). Returns the response,
    /// e.g. "Success: clamped into range".
    [TestHook("GunPowdered.example.set")]
    private static string ExampleSet(double value)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.ExampleSet(value={value})");
        }

        if (ModInstaller.Current == null)
        {
            return "Failed: mod not installed";
        }

        string setValue = ExampleCommands.SetValue(ModInstaller.Current.Deps.Commands, (float)value).ToString();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.ExampleSet: returns {setValue} (line 189)");
        }

        return setValue;
    }

    /// Generates a real location (e.g. Crypt2, TrollCave02, MountainCave02, FireHole) several times through the game's
    /// own ZoneSystem.SpawnLocation (SpawnMode.Full), so the mod's placement patches run as in a real world. Returns
    /// "spawned N of M". Each copy is far from the others, in the interior band for dungeons.
    [TestHook("GunPowdered.spawnLocations")]
    private static string SpawnLocations(string name, int count)
    {
        ZoneSystem zs = ZoneSystem.instance;
        ZoneSystem.ZoneLocation loc = FindLocation(zs, name);
        MethodInfo method = AccessTools.Method(typeof(ZoneSystem), "SpawnLocation");
        string answer;
        if (loc == null || method == null)
        {
            answer = "FAIL: no location " + name + " or no ZoneSystem.SpawnLocation";
        }
        else
        {
            float height = HasRooms(loc) ? 5000f : 40f;
            int ok = Enumerable.Range(0, count).Count(i =>
                method.Invoke(zs, ArgumentsFor(method, loc, i,
                    new Vector3(-6000f + i % 10 * 400f, height, -6000f + i / 10 * 400f))) != null);
            answer = "spawned " + ok + " of " + count;
        }

        ModLog.Info($"ModTestHooks.SpawnLocations: {name}, returns {answer}");
        return answer;
    }

    /// <summary>The game's location with its prefab loaded, or null.</summary>
    private static ZoneSystem.ZoneLocation FindLocation(ZoneSystem zs, string name)
    {
        ZoneSystem.ZoneLocation loc = zs != null ? zs.m_locations.Find(l => l.m_prefabName == name) : null;
        if (loc != null && loc.m_prefab != null)
        {
            loc.m_prefab.Load();
        }

        ModLog.Verbose($"ModTestHooks.FindLocation: {name}, found {loc != null}");
        return loc;
    }

    private static bool HasRooms(ZoneSystem.ZoneLocation loc)
    {
        bool rooms = loc.m_prefab != null && loc.m_prefab.IsLoaded &&
                     loc.m_prefab.Asset.GetComponentInChildren<DungeonGenerator>(true) != null;
        ModLog.Verbose($"ModTestHooks.HasRooms: {loc.m_prefabName}, returns {rooms}");
        return rooms;
    }

    /// <summary>The arguments by their types, so a changed parameter order of the game does not matter.</summary>
    private static object[] ArgumentsFor(MethodInfo method, ZoneSystem.ZoneLocation loc, int i, Vector3 pos)
    {
        var known = new Dictionary<Type, object>
        {
            { typeof(ZoneSystem.ZoneLocation), loc },
            { typeof(int), FirstNumber + i },
            { typeof(Vector3), pos },
            { typeof(Quaternion), Quaternion.identity },
            { typeof(ZoneSystem.SpawnMode), ZoneSystem.SpawnMode.Full },
            { typeof(List<GameObject>), new List<GameObject>() }
        };
        ModLog.Verbose($"ModTestHooks.ArgumentsFor: {loc.m_prefabName} #{i} at {pos:0}");
        return method.GetParameters().Select(p => ArgumentFor(known, p)).ToArray();
    }

    private static object ArgumentFor(Dictionary<Type, object> known, ParameterInfo p)
    {
        object other = p.HasDefaultValue ? p.DefaultValue : null;
        object value = known.TryGetValue(p.ParameterType, out object found) ? found : other;
        ModLog.Verbose($"ModTestHooks.ArgumentFor: {p.Name}, returns {RuleLog.Shown(value)}");
        return value;
    }

    /// Like spawnLocations, but one copy at a time with the player standing at it (objects far from every player are
    /// never kept active): starts a coroutine, returns "started N". Poll GunPowdered.spawnLeft until it is 0; the
    /// player goes back to the arena afterwards.
    [TestHook("GunPowdered.spawnNear")]
    private static string SpawnNear(string name, int count, double waitSeconds)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.SpawnNear(name={name}, count={count}, waitSeconds={waitSeconds})");
        }

        if (_spawnLeft > 0)
        {
            return "FAIL: a spawn run is still going (" + _spawnLeft + " left)";
        }

        _spawnLeft = count;
        Plugin.Instance.StartCoroutine(SpawnNearRun(name, count, (float)waitSeconds));
        string spawnNearResult = "started " + count;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.SpawnNear: returns {spawnNearResult} (line 240)");
        }

        return spawnNearResult;
    }

    [TestHook("GunPowdered.spawnLeft")]
    private static int SpawnLeft()
    {
        return _spawnLeft;
    }

    private static IEnumerator SpawnNearRun(string name, int count, float waitSeconds)
    {
        ZoneSystem zs = ZoneSystem.instance;
        ZoneSystem.ZoneLocation loc = FindLocation(zs, name);
        int made = 0;
        if (loc != null)
        {
            bool interior = HasRooms(loc);
            Vector3 start = Player.m_localPlayer != null ? Player.m_localPlayer.transform.position : Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = interior ? InTheRow(i) : OnTheArena(zs, start, i);
                yield return new WaitForSeconds(1f);
                made += zs.TestSpawnLocation(name, pos) ? 1 : 0;
                yield return new WaitForSeconds(waitSeconds);
                _spawnLeft = count - i - 1;
            }

            TestArena.MovePlayer();
        }
        else
        {
            ModLog.Warn("spawnNear: no location " + name);
        }

        ModLog.Verbose("spawnNear: " + name + " " + made + " of " + count + " created");
        _spawnLeft = 0;
    }

    /// <summary>Locations with rooms stand in a row high up; the player goes along.</summary>
    private static Vector3 InTheRow(int i)
    {
        var pos = new Vector3(RowStart + i * RowStep, RowHeight, RowDepth);
        Player player = Player.m_localPlayer;
        if (player != null)
        {
            player.transform.position = pos + Vector3.up * ArriveHeight;
        }

        ModLog.Verbose($"ModTestHooks.InTheRow: #{i}, returns {pos:0}");
        return pos;
    }

    /// <summary>
    ///     Outdoor locations: on the flat arena ground beside the player, where the terrain collider exists (the floor
    ///     ray of the placers needs it).
    /// </summary>
    private static Vector3 OnTheArena(ZoneSystem zs, Vector3 start, int i)
    {
        Vector3 pos = start + new Vector3(-30f + i % 6 * 12f, 0f, 25f + i / 6 * 14f);
        zs.GetGroundHeight(pos, out pos.y);
        ModLog.Verbose($"ModTestHooks.OnTheArena: #{i}, returns {pos:0.0}");
        return pos;
    }

    /// How many live game objects have a prefab name starting with the given text (counts the deposits the placement
    /// patches made).
    [TestHook("GunPowdered.countObjects")]
    private static int CountObjects(string prefix)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.CountObjects(prefix={prefix})");
        }

        int n = 0;
        foreach (ZNetView view in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
        {
            if (view != null && view.gameObject.name.StartsWith(prefix))
            {
                n++;
            }
        }

        int countObjectsResult = n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.CountObjects: returns {countObjectsResult} (line 298)");
        }

        return countObjectsResult;
    }

    /// Is the guano deposit one of the vegetation entries of an alt biome called Bat Swamp (BatSwampPatch ran)? Returns
    /// the number of entries.
    [TestHook("GunPowdered.batSwampEntries")]
    private static int BatSwampEntries()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("ModTestHooks.BatSwampEntries()");
        }

        int n = 0;
        foreach (AltBiomeList list in ZoneSystem.instance.m_altBiomeLists)
        {
            foreach (AltBiome alt in list.m_alts)
            {
                if (alt.m_name == "Bat Swamp")
                {
                    foreach (ZoneSystem.ZoneVegetation v in alt.m_addVegetation)
                    {
                        if (v.m_name == "GP_GuanoDeposit")
                        {
                            n++;
                        }
                    }
                }
            }
        }

        int batSwampEntriesResult = n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.BatSwampEntries: returns {batSwampEntriesResult} (line 310)");
        }

        return batSwampEntriesResult;
    }

    /// D-033: generates N real caves of one kind and goes in through each entrance like a player; poll caveRunLeft
    /// until 0, then read caveRunResult.
    [TestHook("GunPowdered.enterCaves")]
    private static string EnterCaves(string name, int count)
    {
        return CaveEntryRun.Start(name, count);
    }

    [TestHook("GunPowdered.caveRunLeft")]
    private static int CaveRunLeft()
    {
        return CaveEntryRun.Left;
    }

    /// "&lt;name&gt;: caves N, entrance E, entered T of E, filled F, planned P, placed Q" (filled / planned / placed
    /// count since the game started).
    [TestHook("GunPowdered.caveRunResult")]
    private static string CaveRunResult()
    {
        return CaveEntryRun.Result();
    }

    /// "ok" when the last cave run entered every cave and placed every planned deposit, else "bad: &lt;first
    /// problem&gt;".
    [TestHook("GunPowdered.caveRunVerdict")]
    private static string CaveRunVerdict()
    {
        return CaveEntryRun.Verdict();
    }

    /// EXAMPLE: the current value.
    [TestHook("GunPowdered.example.value")]
    private static double ExampleValue()
    {
        return ExampleFeature.Instance != null ? ExampleFeature.Instance.Value : double.NaN;
    }
}
