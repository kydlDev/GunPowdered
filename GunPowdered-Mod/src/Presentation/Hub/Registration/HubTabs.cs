// HubTabs.cs - What this mod puts into the KY hub of KydlCore (F6) - the mod DECLARES its page here, ...

using GunPowdered.Core;
using BepInEx.Configuration;
using GunPowdered.Bootstrap;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;

namespace GunPowdered.Presentation.Hub.Registration;

/// <summary>
///     What this mod puts into the KY hub of KydlCore (F6) - the mod DECLARES its page here, KydlCore draws it
///     (MIGRATION_DECISIONS B11). There is NO menu key, window or input lock in this mod: KydlCore owns them. Row 1 of
///     the hub shows this mod (SetModTitle), row 2 its tabs. The settings tab is always there; a feature's own tab is
///     added by its Start and removed by its Stop (FeatureRegistry), so a feature that is switched off leaves no stale
///     tab behind.
/// </summary>
internal static class HubTabs
{
    internal const string SettingsId = "settings";
    private const int SettingsOrder = 100;

    /// Once from ModInstaller.Install: the mod's title and its settings tab. Expected outcome: the settings tab is
    /// registered.
    internal static bool RegisterModPage(ConfigFile config)
    {
        KyHub.SetModTitle(Plugin.ModGuid, Plugin.ModName);
        KyConfigText.RegisterTabs("Settings"); // the tab title is translatable through English.json (1.3.0)
        KyTab settings = KyHub.AddTab(Plugin.ModGuid, SettingsId, Loc.T("gunpowdered_tab_settings"),
            () => KyHub.ConfigEntries(config), SettingsOrder);
        ModLog.Verbose("HubTabs: title + settings tab " + (settings != null ? "registered" : "FAILED"));
        return settings != null;
    }

    /// Mod unload: every tab of this mod is removed. Expected outcome: the settings tab is gone.
    internal static bool UnregisterModPage()
    {
        bool unregisterModPageResult = RemoveTab(SettingsId);
        if (RuleLog.Due("HubTabs.UnregisterModPage:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("HubTabs.UnregisterModPage:3", RuleLog.StatusSeconds,
                $"HubTabs.UnregisterModPage: returns {RuleLog.Shown(unregisterModPageResult)}");
        }

        return unregisterModPageResult;
    }

    private static bool RemoveTab(string id)
    {
        bool removed = KyHub.RemoveTab(Plugin.ModGuid, id);
        bool gone = !KyHub.HasTab(Plugin.ModGuid, id);
        ModLog.Verbose("HubTabs: tab '" + id + "' " + (removed ? "removed" : "was not registered") +
                       (gone ? "" : " - STILL THERE"));
        return gone;
    }
}
