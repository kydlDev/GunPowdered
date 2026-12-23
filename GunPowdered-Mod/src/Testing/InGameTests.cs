// InGameTests.cs - In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds ...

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
    /// The player config is bound and the mod is switched on.
    private static string Startup_ConfigBound()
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
    private static string Startup_FeaturesInstalled()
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
    private static string Startup_CoreLoaded()
    {
        bool loaded = Chainloader.PluginInfos.ContainsKey("com.kydldev.KydlCore");
        ModLog.Verbose("InGameTests: Startup_CoreLoaded " + loaded);
        return loaded
            ? "PASS: com.kydldev.KydlCore is loaded"
            : "FAIL: com.kydldev.KydlCore is not loaded (this mod requires it)";
    }

    /// The AssetBundle was loaded (embedded in the DLL) and holds the prefabs and icons (D-027 / D-028).
    private static string Startup_BundleLoaded()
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
        return n >= 22
            ? "PASS: bundle has " + n + " assets"
            : "FAIL: bundle has " + n + " assets, expected at least 22 (11 prefabs + 11 icons)";
    }

    /// Every item, piece and deposit prefab carries the bundle model (child gp_model with a renderer and a real
    /// shader), and items an icon.
    private static string World_BundleModels()
    {
        var bad = new StringBuilder();
        int ok = 0;
        foreach (ItemSpec s in ItemCatalog.All)
        {
            GameObject go = KyPrefabs.Get(s.Id);
            if (go == null)
            {
                bad.Append(s.Id).Append(" missing; ");
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "InGameTests.World_BundleModels: skips to the next item (continue) because go == null (line " +
                            "63)");
                }

                continue;
            }

            Transform model = WorldModel(go.transform);
            if (model == null)
            {
                bad.Append(s.Id).Append(" no gp_model; ");
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "InGameTests.World_BundleModels: skips to the next item (continue) because model == null " +
                            "(line 65)");
                }

                continue;
            }

            Renderer[] rends = model.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0)
            {
                bad.Append(s.Id).Append(" no renderer; ");
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "InGameTests.World_BundleModels: skips to the next item (continue) because rends.Length == 0 " +
                            "(line 67)");
                }

                continue;
            }

            foreach (Renderer r in rends)
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null || m.shader.name.Contains("InternalErrorShader"))
                    {
                        bad.Append(s.Id).Append("/").Append(r.name).Append(" bad shader; ");
                    }
                }
            }

            // the game's navmesh builder needs readable meshes on pieces ("does not allow read access" errors,
            // GameProbe 2026-11-18)
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null && !mf.sharedMesh.isReadable)
                {
                    bad.Append(s.Id).Append("/").Append(mf.name).Append(" mesh not readable; ");
                }
            }

            ItemDrop drop = go.GetComponent<ItemDrop>();
            if (drop != null && (drop.m_itemData.m_shared.m_icons == null ||
                                 drop.m_itemData.m_shared.m_icons.Length == 0 ||
                                 drop.m_itemData.m_shared.m_icons[0] == null))
            {
                bad.Append(s.Id).Append(" no icon; ");
            }

            ok++;
        }

        ModLog.Verbose("InGameTests: World_BundleModels " + ok + " of " + ItemCatalog.All.Count + " ok");
        return bad.Length == 0 ? "PASS: " + ok + " prefabs use the bundle model" : "FAIL: " + bad;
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
    private static string World_ApiPrefabs()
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
    private static string World_PowderMillAutomatic()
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
    private static string World_GrenadeReady()
    {
        ZNetScene scene = ZNetScene.instance;
        GameObject item = scene != null ? scene.GetPrefab(GunPowderedPrefabs.SpikedGrenade) : null;
        GameObject flight = scene != null ? scene.GetPrefab(GrenadeSetup.ProjectileId) : null;
        GameObject blast = scene != null ? scene.GetPrefab(GrenadeSetup.ExplosionId) : null;
        Attack attack = item != null ? item.GetComponent<ItemDrop>().m_itemData.m_shared.m_attack : null;
        Aoe aoe = blast != null ? blast.GetComponent<Aoe>() : null;
        Transform attach = item != null ? item.transform.Find("attach") : null;
        ModLog.Verbose("InGameTests: World_GrenadeReady item " + (item != null) + ", flight " + (flight != null) +
                       ", blast " + (blast != null)
                       + (attack != null
                           ? ", accuracy " + attack.m_projectileAccuracy + "/" + attack.m_projectileAccuracyMin +
                             ", projectile " +
                             (attack.m_attackProjectile != null ? attack.m_attackProjectile.name : "none")
                           : "")
                       + (aoe != null ? ", blast hits props " + aoe.m_hitProps + ", radius " + aoe.m_radius : ""));
        if (item == null || flight == null || blast == null)
        {
            string world_GrenadeReady = "FAIL: missing prefab - item " + (item != null) + ", flight " +
                                        (flight != null) + ", blast " + (blast != null);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"InGameTests.World_GrenadeReady: returns {world_GrenadeReady} because item == null || flight == " +
                        $"null || blast == null (line 140)");
            }

            return world_GrenadeReady;
        }

        if (attack.m_attackProjectile != flight)
        {
            string world_GrenadeReadyResult = "FAIL: the grenade throws " +
                                              (attack.m_attackProjectile != null
                                                  ? attack.m_attackProjectile.name
                                                  : "nothing") + ", not its own flight";
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"InGameTests.World_GrenadeReady: returns {world_GrenadeReadyResult} because " +
                        $"attack.m_attackProjectile != flight (line 141)");
            }

            return world_GrenadeReadyResult;
        }

        if (attack.m_projectileAccuracy > 0f || attack.m_projectileAccuracyMin > 0f || attack.m_randomVelocity)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "InGameTests.World_GrenadeReady: returns \"FAIL: the throw has random spread, it would not " +
                        "follow the arc\" because attack.m_projectileAccuracy > 0f || attack.m_projectileAccuracyMin " +
                        "> 0f || attack.m_randomVelocity (line 142)");
            }

            return "FAIL: the throw has random spread, it would not follow the arc";
        }

        if (aoe == null || !aoe.m_hitProps || aoe.m_hitTerrain)
        {
            string world_GrenadeReadyValue = "FAIL: the blast " + (aoe == null ? "has no Aoe" :
                !aoe.m_hitProps ? "spares buildings (D-100: it must damage them)" : "changes the terrain");
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"InGameTests.World_GrenadeReady: returns {world_GrenadeReadyValue} because aoe == null || " +
                        $"!aoe.m_hitProps || aoe.m_hitTerrain (line 143)");
            }

            return world_GrenadeReadyValue;
        }

        if (attack.m_recoilPushback <= 0f)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "InGameTests.World_GrenadeReady: returns \"FAIL: the throw has no recoil (D-045: every weapon " +
                        "has some)\" because attack.m_recoilPushback <= 0f (line 144)");
            }

            return "FAIL: the throw has no recoil (D-045: every weapon has some)";
        }

        if (attach == null || attach.Find("gp_model") == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "InGameTests.World_GrenadeReady: returns \"FAIL: no clay pot in the hand model (attach)\" " +
                        "because attach == null || attach.Find(\"gp_model\") == null (line 145)");
            }

            return "FAIL: no clay pot in the hand model (attach)";
        }

        string world_GrenadeReady2 = "PASS: grenade, flight and blast ready (radius " + aoe.m_radius +
                                     " m, speed " + attack.m_projectileVel + " m/s, no spread, recoil " +
                                     attack.m_recoilPushback + ", buildings spared)";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"InGameTests.World_GrenadeReady: returns {world_GrenadeReady2} (line 146)");
        }

        return world_GrenadeReady2;
    }

    /// The local player exists once a world is loaded (example of a World_ test; replace with the mod's own checks).
    private static string World_PlayerPresent()
    {
        Player p = Player.m_localPlayer;
        ModLog.Verbose("InGameTests: World_PlayerPresent player " + (p != null ? p.GetPlayerName() : "null"));
        return p != null
            ? "PASS: " + p.GetPlayerName() + " at " + p.transform.position.ToString("F1")
            : "FAIL: no local player 5 s after the world loaded";
    }
}
