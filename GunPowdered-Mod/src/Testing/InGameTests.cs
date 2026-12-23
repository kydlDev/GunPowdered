// InGameTests.cs - In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds ...

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Bootstrap;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Grenades.Infrastructure;
using GunPowdered.Features.Gunpowder.Infrastructure;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;

namespace GunPowdered.Testing;

/// <summary>
///     In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds this class by its NAME
///     `InGameTests`). Startup_* run when the main menu is reached; World_* run 5 s after a world is loaded; both again
///     on GameProbe's RetestKey (PageDown). Each method: static, no parameters, returns a text starting with PASS /
///     FAIL / SKIP and the detail with numbers + units, e.g. "FAIL: coil radius 0.900 m, expected 0.180 m". null or an
///     exception counts as FAIL. Results land in the session report. Keep them cheap and read-only: they also run in
///     players' games when GameProbe is installed there (it never is for players).
/// </summary>
internal static class InGameTests
{
    private const int WantedPrefabs = 22;

    /// The player config is bound and the mod is switched on.
    internal static string Startup_ConfigBound()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("InGameTests.Startup_ConfigBound()");
        }

        if (ModSettings.EnableMod == null)
        {
            return "FAIL: ModSettings.Bind did not run (EnableMod is null)";
        }

        string startup_ConfigBound = ModSettings.On ? "PASS: EnableMod on" : "SKIP: EnableMod is off in the config";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"InGameTests.Startup_ConfigBound: returns {startup_ConfigBound} (line 23)");
        }

        return startup_ConfigBound;
    }

    /// The installer ran and the feature registry holds the mod's features (each started per its Enable switch).
    internal static string Startup_FeaturesInstalled()
    {
        ModInstaller inst = ModInstaller.Current;
        if (inst == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "InGameTests.Startup_FeaturesInstalled: returns \"FAIL: ModInstaller.Install did not run\" " +
                        "because inst == null (line 30)");
            }

            return "FAIL: ModInstaller.Install did not run";
        }

        int running = 0;
        foreach (IFeature f in inst.Features.All)
        {
            if (inst.Features.IsRunning(f.Id))
            {
                running++;
            }
        }

        ModLog.Verbose("InGameTests: Startup_FeaturesInstalled " + inst.Features.Count + " feature(s), " + running +
                       " running");
        return inst.Features.Count > 0
            ? "PASS: " + inst.Features.Count + " feature(s), " + running + " running"
            : "FAIL: no feature registered";
    }

    /// KydlCore (hard dependency, T-070) is loaded: it owns the KY hub (F6) with this mod's tabs.
    internal static string Startup_CoreLoaded()
    {
        bool loaded = Chainloader.PluginInfos.ContainsKey("com.kydldev.KydlCore");
        ModLog.Verbose("InGameTests: Startup_CoreLoaded " + loaded);
        return loaded
            ? "PASS: com.kydldev.KydlCore is loaded"
            : "FAIL: com.kydldev.KydlCore is not loaded (this mod requires it)";
    }

    /// The AssetBundle was loaded (embedded in the DLL) and holds the prefabs and icons (D-027 / D-028).
    internal static string Startup_BundleLoaded()
    {
        AssetBundle b = Plugin.Bundle;
        if (b == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "InGameTests.Startup_BundleLoaded: returns \"FAIL: Plugin.Bundle is null, the mod runs on " +
                        "placeholder looks\" because b == null (line 49)");
            }

            return "FAIL: Plugin.Bundle is null, the mod runs on placeholder looks";
        }

        int n = b.GetAllAssetNames().Length;
        ModLog.Verbose("InGameTests: Startup_BundleLoaded " + n + " assets");
        return n >= WantedPrefabs
            ? "PASS: bundle has " + n + " assets"
            : "FAIL: bundle has " + n + " assets, expected at least 22 (11 prefabs + 11 icons)";
    }

    /// Every item, piece and deposit prefab carries the bundle model (child gp_model with a renderer and a real
    /// shader), and items an icon.
    internal static string World_BundleModels()
    {
        List<string> bad = ItemCatalog.All.SelectMany(s => ModelFaults(KyPrefabs.Get(s.Id)).Select(why => s.Id + why))
            .ToList();
        ModLog.Verbose("InGameTests: World_BundleModels " + ItemCatalog.All.Count + " items, " + bad.Count
            + " fault(s)");
        return bad.Count == 0
            ? "PASS: " + ItemCatalog.All.Count + " prefabs use the bundle model"
            : "FAIL: " + string.Join("; ", bad);
    }

    /// <summary>
    ///     The game's navmesh builder needs readable meshes on pieces ("does not allow read access" errors, GameProbe
    ///     2026-11-18).
    /// </summary>
    private static List<string> ModelFaults(GameObject go)
    {
        var bad = new List<string>();
        Transform model = go != null ? WorldModel(go.transform) : null;
        Renderer[] renderers = model != null
            ? model.GetComponentsInChildren<Renderer>(true)
            : Array.Empty<Renderer>();
        if (renderers.Length == 0)
        {
            bad.Add(" has no bundle model to draw (prefab " + (go != null) + ", gp_model " + (model != null) + ")");
        }
        else
        {
            bad.AddRange(renderers.Where(r => r.sharedMaterials.Any(IsBroken)).Select(r => "/" + r.name
                + " bad shader"));
            bad.AddRange(model.GetComponentsInChildren<MeshFilter>(true)
                .Where(mf => mf.sharedMesh != null && !mf.sharedMesh.isReadable)
                .Select(mf => "/" + mf.name + " mesh not readable"));
            if (HasNoIcon(go.GetComponent<ItemDrop>()))
            {
                bad.Add(" no icon");
            }
        }

        ModLog.Verbose($"InGameTests.ModelFaults: {(go != null ? go.name : "no prefab")}, returns {bad.Count}");
        return bad;
    }

    private static bool IsBroken(Material m)
    {
        bool broken = m == null || m.shader == null || m.shader.name.Contains("InternalErrorShader");
        ModLog.Verbose($"InGameTests.IsBroken: returns {broken}");
        return broken;
    }

    private static bool HasNoIcon(ItemDrop drop)
    {
        Sprite[] icons = drop != null ? drop.m_itemData.m_shared.m_icons : null;
        bool none = drop != null && (icons == null || icons.Length == 0 || icons[0] == null);
        ModLog.Verbose($"InGameTests.HasNoIcon: an item {drop != null}, returns {none}");
        return none;
    }

    // the prefab's own bundle model: a direct child gp_model, or one a feature moved under a pivot of its own (the
    // Cannon Stock turns its look on "pivot", D-052; run cannonA showed the root-only lookup failing for it). The hand
    // copy under "attach" does not count as the world model.
    private static Transform WorldModel(Transform root)
    {
        Transform direct = root.Find("gp_model");
        if (direct != null)
        {
            Transform worldModel = direct;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"InGameTests.WorldModel: returns {worldModel} because direct != null (line 87)");
            }

            return worldModel;
        }

        foreach (Transform child in root)
        {
            if (child.name == "attach")
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "InGameTests.WorldModel: skips to the next item (continue) because child.name == \"attach\" " +
                            "(line 90)");
                }

                continue;
            }

            Transform nested = child.Find("gp_model");
            if (nested != null)
            {
                ModLog.Verbose("InGameTests: " + root.name + " carries its model under " + child.name);
                return nested;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose("InGameTests.WorldModel: returns null (line 98)");
        }

        return null;
    }

    /// The public API (GunPowderedApi) names prefabs that exist in the game: what another mod gets from it can be
    /// spawned and used.
    internal static string World_ApiPrefabs()
    {
        var missing = new StringBuilder();
        foreach (string id in GunPowderedApi.AllPrefabs)
        {
            if (ZNetScene.instance == null || ZNetScene.instance.GetPrefab(id) == null)
            {
                missing.Append(id).Append(' ');
            }
        }

        int n = GunPowderedApi.AllPrefabs.Count;
        ModLog.Verbose("InGameTests: World_ApiPrefabs " + n + " names, missing: " +
                       (missing.Length == 0 ? "none" : missing.ToString()));
        return missing.Length == 0
            ? "PASS: all " + n + " API prefab names exist (API version " + GunPowderedApi.ApiVersion + ")"
            : "FAIL: not registered: " + missing;
    }

    /// The Powder Mill is automatic (D-137): its prefab carries the PowderMill batch station and the turning arm, and
    /// no crafting station any more (no Craft menu; D-040 "works in the open" holds because nothing asks for a roof).
    internal static string World_PowderMillAutomatic()
    {
        GameObject go = ZNetScene.instance != null
            ? ZNetScene.instance.GetPrefab(GunPowderedApi.Prefabs.PowderMill)
            : null;
        if (go == null)
        {
            ModLog.Verbose("InGameTests: World_PowderMillAutomatic prefab missing");
            return "FAIL: GP_PowderMill is not registered";
        }

        bool mill = go.GetComponent<PowderMill>() != null;
        bool spin = go.GetComponent<PowderMillSpin>() != null;
        bool station = go.GetComponent<CraftingStation>() != null;
        ModLog.Verbose($"InGameTests: World_PowderMillAutomatic mill {mill}, arm {spin}, crafting station {station}");
        if (!mill || !spin)
        {
            return $"FAIL: the Powder Mill lacks its automatic parts (mill {mill}, arm {spin})";
        }

        string world_PowderMillAutomatic = station
            ? "FAIL: the Powder Mill still has a crafting station"
            : "PASS: the Powder Mill grinds by itself (no crafting station)";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"InGameTests.World_PowderMillAutomatic: returns {world_PowderMillAutomatic} (line 123)");
        }

        return world_PowderMillAutomatic;
    }

    /// The Spiked Grenade (D-047) is wired as approved: its own flight and blast prefabs are registered, the throw has
    /// no random spread, the blast damages buildings, trees and rocks normally (D-100) but not the terrain, and the
    /// hand shows the clay pot.
    internal static string World_GrenadeReady()
    {
        ZNetScene scene = ZNetScene.instance;
        GameObject item = scene != null ? scene.GetPrefab(GunPowderedPrefabs.SpikedGrenade) : null;
        GameObject flight = scene != null ? scene.GetPrefab(GrenadeSetup.ProjectileId) : null;
        GameObject blast = scene != null ? scene.GetPrefab(GrenadeSetup.ExplosionId) : null;
        string fault = item == null || flight == null || blast == null
            ? "missing prefab - item " + (item != null) + ", flight " + (flight != null) + ", blast " + (blast != null)
            : ThrowFault(item.GetComponent<ItemDrop>().m_itemData.m_shared.m_attack, flight) ??
              BlastFault(blast.GetComponent<Aoe>()) ?? HandFault(item.transform.Find("attach"));
        ModLog.Verbose("InGameTests.World_GrenadeReady: fault " + (fault ?? "none"));
        return fault == null
            ? "PASS: grenade, flight and blast ready (own flight, no spread, recoil, damages buildings, hand model)"
            : "FAIL: " + fault;
    }

    private static string ThrowFault(Attack attack, GameObject flight)
    {
        string fault = null;
        if (attack.m_attackProjectile != flight)
        {
            fault = "the grenade does not throw its own flight";
        }
        else if (attack.m_projectileAccuracy > 0f || attack.m_projectileAccuracyMin > 0f || attack.m_randomVelocity)
        {
            fault = "the throw has random spread, it would not follow the arc";
        }
        else if (attack.m_recoilPushback <= 0f)
        {
            fault = "the throw has no recoil (D-045: every weapon has some)";
        }
        else
        {
            // the throw is right
        }

        ModLog.Verbose($"InGameTests.ThrowFault: speed {attack.m_projectileVel} m/s, returns {fault ?? "none"}");
        return fault;
    }

    private static string BlastFault(Aoe aoe)
    {
        bool right = aoe != null && aoe.m_hitProps && !aoe.m_hitTerrain;
        string fault = right
            ? null
            : "the blast has no Aoe, spares buildings (D-100: it must damage them) or changes the terrain";
        ModLog.Verbose($"InGameTests.BlastFault: returns {fault ?? "none"}");
        return fault;
    }

    private static string HandFault(Transform attach)
    {
        string fault = attach == null || attach.Find("gp_model") == null
            ? "no clay pot in the hand model (attach)"
            : null;
        ModLog.Verbose($"InGameTests.HandFault: returns {fault ?? "none"}");
        return fault;
    }

    /// The local player exists once a world is loaded (example of a World_ test; replace with the mod's own checks).
    internal static string World_PlayerPresent()
    {
        Player p = Player.m_localPlayer;
        ModLog.Verbose("InGameTests: World_PlayerPresent player " + (p != null ? p.GetPlayerName() : "null"));
        return p != null
            ? "PASS: " + p.GetPlayerName() + " at " + p.transform.position.ToString("F1")
            : "FAIL: no local player 5 s after the world loaded";
    }
}
