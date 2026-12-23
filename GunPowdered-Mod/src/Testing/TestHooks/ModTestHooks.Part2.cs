// ModTestHooks.Part2.cs - more members of ModTestHooks (class split: no class over 500 lines)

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
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.SpawnLocations(name={name}, count={count})");
        }

        ZoneSystem zs = ZoneSystem.instance;
        if (zs == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "ModTestHooks.SpawnLocations: returns \"FAIL: no ZoneSystem\" because zs == null (line 199)");
            }

            return "FAIL: no ZoneSystem";
        }

        ZoneSystem.ZoneLocation loc = zs.m_locations.Find(l => l.m_prefabName == name);
        if (loc == null)
        {
            string spawnLocationsResult = "FAIL: no location " + name;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"ModTestHooks.SpawnLocations: returns {spawnLocationsResult} because loc == null (line 201)");
            }

            return spawnLocationsResult;
        }

        if (loc.m_prefab != null)
        {
            loc.m_prefab.Load();
        }

        MethodInfo method = AccessTools.Method(typeof(ZoneSystem), "SpawnLocation");
        if (method == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "ModTestHooks.SpawnLocations: returns \"FAIL: ZoneSystem.SpawnLocation not found\" because " +
                        "method == null (line 204)");
            }

            return "FAIL: ZoneSystem.SpawnLocation not found";
        }

        ParameterInfo[] pars = method.GetParameters();
        bool interior = loc.m_prefab != null && loc.m_prefab.IsLoaded &&
                        loc.m_prefab.Asset.GetComponentInChildren<DungeonGenerator>(true) != null;
        int ok = 0;
        for (int i = 0; i < count; i++)
        {
            object[] args = new object[pars.Length];
            var pos = new Vector3(-6000f + i % 10 * 400f, interior ? 5000f : 40f, -6000f + i / 10 * 400f);
            for (int p = 0; p < pars.Length; p++)
            {
                Type t = pars[p].ParameterType;
                if (t == typeof(ZoneSystem.ZoneLocation))
                {
                    args[p] = loc;
                }
                else if (t == typeof(int))
                {
                    args[p] = 1000 + i;
                }
                else if (t == typeof(Vector3))
                {
                    args[p] = pos;
                }
                else if (t == typeof(Quaternion))
                {
                    args[p] = Quaternion.identity;
                }
                else if (t == typeof(ZoneSystem.SpawnMode))
                {
                    args[p] = ZoneSystem.SpawnMode.Full;
                }
                else if (t == typeof(List<GameObject>))
                {
                    args[p] = new List<GameObject>();
                }
                else
                {
                    args[p] = pars[p].HasDefaultValue ? pars[p].DefaultValue : null;
                }
            }

            if (method.Invoke(zs, args) != null)
            {
                ok++;
            }
        }

        string why = ok == 0
            ? " (prefab loaded " + (loc.m_prefab != null && loc.m_prefab.IsLoaded) + ", valid " +
              (loc.m_prefab != null && loc.m_prefab.IsValid) + ", method returns " + method.ReturnType.Name +
              ", enabled " + loc.m_enable + ")"
            : "";
        string spawnLocationsValue = "spawned " + ok + " of " + count + why;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModTestHooks.SpawnLocations: returns {spawnLocationsValue} (line 226)");
        }

        return spawnLocationsValue;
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
        ZoneSystem.ZoneLocation loc = zs != null ? zs.m_locations.Find(l => l.m_prefabName == name) : null;
        MethodInfo method = AccessTools.Method(typeof(ZoneSystem), "SpawnLocation");
        if (loc == null || method == null)
        {
            ModLog.Warn("spawnNear: no location " + name + " or no SpawnLocation method");
            _spawnLeft = 0;
            yield break;
        }

        if (loc.m_prefab != null)
        {
            loc.m_prefab.Load();
        }

        bool interior = loc.m_prefab != null && loc.m_prefab.IsLoaded &&
                        loc.m_prefab.Asset.GetComponentInChildren<DungeonGenerator>(true) != null;
        Patches info = Harmony.GetPatchInfo(method);
        if (info != null)
        {
            foreach (Patch pf in info.Prefixes)
            {
                ModLog.Verbose("spawnNear: SpawnLocation prefix " + pf.owner + " " + pf.PatchMethod.DeclaringType.Name +
                               "." + pf.PatchMethod.Name + " prio " + pf.priority);
            }

            foreach (Patch pf in info.Postfixes)
            {
                ModLog.Verbose("spawnNear: SpawnLocation postfix " + pf.owner + " " +
                               pf.PatchMethod.DeclaringType.Name + "." + pf.PatchMethod.Name);
            }

            foreach (Patch pf in info.Transpilers)
            {
                ModLog.Verbose("spawnNear: SpawnLocation transpiler " + pf.owner + " " +
                               pf.PatchMethod.DeclaringType.Name + "." + pf.PatchMethod.Name);
            }
        }

        int made = 0;
        Vector3 start = Player.m_localPlayer != null ? Player.m_localPlayer.transform.position : Vector3.zero;
        for (int i = 0; i < count; i++)
        {
            Vector3 pos;
            if (interior)
            {
                pos = new Vector3(-3000f + i * 300f, 5000f, 3000f);
                Player player = Player.m_localPlayer;
                if (player != null)
                {
                    player.transform.position = pos + Vector3.up * 3f;
                }
            }
            else
            {
                // outdoor locations: on the flat arena ground beside the player, where the terrain collider exists (the
                // floor ray of the placers needs it)
                Vector3 around = start + new Vector3(-30f + i % 6 * 12f, 0f, 25f + i / 6 * 14f);
                float ground;
                zs.GetGroundHeight(around, out ground);
                pos = new Vector3(around.x, ground, around.z);
            }

            yield return new WaitForSeconds(1f);
            if (zs.TestSpawnLocation(name, pos))
            {
                made++;
            }

            yield return new WaitForSeconds(waitSeconds);
            _spawnLeft = count - i - 1;
        }

        ModLog.Verbose("spawnNear: " + name + " " + made + " of " + count + " created");
        _spawnLeft = 0;
        TestArena.MovePlayer();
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
