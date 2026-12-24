// GunpowderFeature.cs - Gunpowder: the Powder Mill station and the Gunpowder item (GunpowderRules). The items, ...

using System;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Features.Gunpowder.Infrastructure;

/// <summary>
///     Gunpowder: the Powder Mill station and the Gunpowder item (GunpowderRules). The items, pieces and deposits are
///     cloned from vanilla placeholders by the ItemRegistry; this adapter queues them and turns their recipes and
///     pieces on and off with the feature switch. The behaviour (what the pieces do in the world) comes with PLAN
///     T-007.
/// </summary>
internal sealed class GunpowderFeature : IFeature
{
    internal const string FeatureId = "gunpowder";
    private readonly FeatureLifecycle _lifecycle = new(FeatureId, () => ModSettings.EnableGunpowder);

    internal GunpowderFeature()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"GunpowderFeature.GunpowderFeature - tick {Environment.TickCount}");
        }

        ItemRegistry.Register(FeatureId, ItemCatalog.Gunpowder, ItemCatalog.PowderMill, ItemCatalog.MillGrindstone,
            ItemCatalog.MillSieve, ItemCatalog.MillOven);
    }

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Take("GunpowderFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("GunpowderFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"GunpowderFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => ItemRegistry.SetEnabled(FeatureId, true));
        if (RuleLog.Take("GunpowderFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("GunpowderFeature.Start:3", RuleLog.StatusSeconds,
                $"GunpowderFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        bool stopResult = _lifecycle.Stop(() => ItemRegistry.SetEnabled(FeatureId, false));
        if (RuleLog.Take("GunpowderFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("GunpowderFeature.Stop:5", RuleLog.StatusSeconds,
                $"GunpowderFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }
}
