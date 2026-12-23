// Plugin.cs - GunPowdered: TBD - ask the user and update this line. Entry point. Order in Awake ...

using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using GunPowdered.Configuration;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Ui;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Integrations.Harmony;
using UnityEngine;

namespace GunPowdered.Bootstrap;

/// <summary>
///     GunPowdered: TBD - ask the user and update this line. Entry point. Order in Awake matters: log first, then the
///     config (player settings), then text, then everything that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
// HARD dependency on KydlCore (T-070): BepInEx loads KydlCore first and refuses to load this mod without it (or with an
// older one). The version here = the KydlCore version in manifest.json (a test checks it). Raise both together when the
// mod needs a newer KydlCore.
[BepInDependency("com.kydldev.KydlCore", "1.3.0")]
// Network check: Configuration\ModSync.cs (KydlCore 1.2.0 KyNetwork, EveryoneMustHave). Reason in docs\Dependencies.md.
public sealed class Plugin : BaseUnityPlugin
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    internal const string ModGuid = "com.kydldev.GunPowdered";
    internal const string ModName = "GunPowdered";
    internal const string ModVersion = "1.0.3";
    internal const string BundleName = "gunpowdered";

    internal static Plugin Instance { get; set; }

    /// This mod's AssetBundle (null while the mod has none yet: Unity has not built one).
    internal static AssetBundle Bundle { get; set; }

    private ModInstaller _installer;

    private void Awake()
    {
        Instance = this;
        ModLog.Init(Logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        RuleLog.Sink = ModLog.Verbose; // the pure code logs through ModLog (rule 8)
        RuleLog.DebugOn = () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value;
        ModLog.Info(ModName + " " + ModVersion + " loaded (dll built " +
                    File.GetLastWriteTime(typeof(Plugin).Assembly.Location).ToString("yyyy-MM-dd HH:mm:ss") +
                    ")");

        // the UI kit, its log, the input lock and the F6 hub belong to KydlCore: this mod sets no log sink / owner /
        // lock and has no menu key
        ModSync.Start(); // the version check when a player joins a server (KyNetwork; before the settings are bound)
        ModSettings.Bind(Config);
        Loc.Register(UiText.En); // Ui. = GunPowdered.Ui (the Unity project's views and texts, linked into the mod)

        Bundle = KyBundles.Load(BundleName);
        GunSkills.Register(); // D-157: Explosives, Muskets, Cannons (icons from the bundle)
        // Harmony patches live in src/Integrations/Harmony (MIGRATION_DECISIONS A5); each one asks the FeatureRegistry
        // whether its feature runs
        KyPatches.ApplyAll(new Harmony(ModGuid), "parts of the mod do not work");
        _installer = new ModInstaller(Config);
        bool installed =
            _installer.Install(); // features + the mod's KY hub page (F6), started per their Enable switches
        KyConfigText.Register(Config); // after the last Bind: F6 / F1 texts come from English.json (1.3.0)
        ModLog.Verbose("Plugin: Awake finished, installer " + (installed ? "ok" : "had failures"));
    }

    private void OnDestroy()
    {
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        ModLog.Verbose($"Plugin: destroyed - tick {System.Environment.TickCount}");
    }
}
