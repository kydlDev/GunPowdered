// MusketFeature.cs - The Iron Musket (D-045 item 3, D-076): the item and its ammunition chain (Paper, Iron ...

using System;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Features.Musket.Infrastructure;

/// <summary>
///     The Iron Musket (D-045 item 3, D-076): the item and its ammunition chain (Paper, Iron Bullet, Paper Cartridge:
///     D-080 / D-081), cloned from vanilla placeholders by the ItemRegistry. This adapter queues them and turns its
///     recipe on and off with [General] Enable Musket. Loading, aiming and the shot come with the next T-009c stages.
/// </summary>
internal sealed class MusketFeature : IFeature
{
    internal const string FeatureId = "musket";
    private readonly FeatureLifecycle _lifecycle = new(FeatureId, () => ModSettings.EnableMusket);

    internal MusketFeature()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketFeature.MusketFeature - tick {Environment.TickCount}");
        }

        ItemRegistry.Register(FeatureId, ItemCatalog.Musket, ItemCatalog.Paper, ItemCatalog.IronBullet,
            ItemCatalog.PaperCartridge);
        // the reload key (D-100) - registered once at start, so the key hint and the binding exist before the HUD
        MusketInput.Register();
    }

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Take("MusketFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"MusketFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => ItemRegistry.SetEnabled(FeatureId, true));
        if (RuleLog.Take("MusketFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketFeature.Start:3", RuleLog.StatusSeconds,
                $"MusketFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        bool stopResult = _lifecycle.Stop(() => ItemRegistry.SetEnabled(FeatureId, false));
        if (RuleLog.Take("MusketFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketFeature.Stop:5", RuleLog.StatusSeconds,
                $"MusketFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }
}
