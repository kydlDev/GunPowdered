// Plugin.cs - GunPowdered: TBD - ask the user and update this line. Entry point. Order in Awake ...

using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Ui;
using HarmonyLib;
using KydlCore.Common;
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
public sealed class Plugin : BaseUnityPlugin, IDisposable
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

    private ConfigReloader _cfgWatcher;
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
        _cfgWatcher = new ConfigReloader(Config);
        Loc.Register(UiText.En); // Ui. = GunPowdered.Ui (the Unity project's views and texts, linked into the mod)

        Bundle = KyBundles.Load(BundleName);
        GunSkills.Register(); // D-157: Explosives, Muskets, Cannons (icons from the bundle)
        // Harmony patches live in src/Integrations/Harmony (MIGRATION_DECISIONS A5); each one asks the FeatureRegistry
        // whether its feature runs
        new Harmony(ModGuid).PatchAll(typeof(Plugin).Assembly);
        _installer = new ModInstaller(Config);
        bool installed =
            _installer.Install(); // features + the mod's KY hub page (F6), started per their Enable switches
        KyConfigText.Register(Config); // after the last Bind: F6 / F1 texts come from English.json (1.3.0)
        Config.SettingChanged +=
            OnSettingChanged; // a player's config change switches features at once (PROJECT_RULES 17)
        ModLog.Verbose("Plugin: Awake finished (architecture " + Architecture.Tag +
                       ", Harmony patches applied, installer " + (installed ? "ok" : "had failures") + ")");
    }

    private void Update()
    {
        if (RuleLog.Take("Plugin.Update", RuleLog.StatusSeconds))
        {
            ModLog.Every("Plugin.Update", RuleLog.StatusSeconds,
                $"Plugin.Update - tick {System.Environment.TickCount}");
        }

        if (_cfgWatcher != null)
        {
            _cfgWatcher.Tick();
        }
    }

    private void OnDestroy()
    {
        Config.SettingChanged -= OnSettingChanged;
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        Dispose();
        ModLog.Verbose($"Plugin: destroyed - tick {System.Environment.TickCount}");
    }

    /// <summary>Stops watching the config file (called when the plugin is destroyed; a second call does
    /// nothing).</summary>
    public void Dispose()
    {
        bool watched = _cfgWatcher != null;
        _cfgWatcher?.Dispose();
        _cfgWatcher = null;
        ModLog.Verbose($"Plugin.Dispose: config watcher stopped {watched}");
    }

    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        ModLog.Verbose("Plugin: config [" + e.ChangedSetting.Definition.Section + "] " +
                       e.ChangedSetting.Definition.Key + " changed - refreshing the features");
        if (_installer != null)
        {
            _installer.Refresh();
        }
    }
}
