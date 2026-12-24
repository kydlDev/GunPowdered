// WaterFeature.cs - Water: the Water item, the Bucket (empty / full) and the Rain Barrel ...

using System;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Features.Water.Infrastructure;

/// <summary>
///     Water: the Water item, the Bucket (empty / full) and the Rain Barrel (RainBarrelRules). The items, pieces and
///     deposits are cloned from vanilla placeholders by the ItemRegistry; this adapter queues them and turns their
///     recipes and pieces on and off with the feature switch. The behaviour (what the pieces do in the world) comes
///     with PLAN T-007.
/// </summary>
internal sealed class WaterFeature : IFeature
{
    internal const string FeatureId = "water";
    private readonly FeatureLifecycle _lifecycle = new(FeatureId, () => ModSettings.EnableWater);

    internal WaterFeature()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"WaterFeature.WaterFeature - tick {Environment.TickCount}");
        }

        ItemRegistry.Register(FeatureId, ItemCatalog.Water, ItemCatalog.Bucket, ItemCatalog.BucketFull,
            ItemCatalog.RainBarrel);
    }

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Take("WaterFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("WaterFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"WaterFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => ItemRegistry.SetEnabled(FeatureId, true));
        if (RuleLog.Take("WaterFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("WaterFeature.Start:3", RuleLog.StatusSeconds,
                $"WaterFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        bool stopResult = _lifecycle.Stop(() => ItemRegistry.SetEnabled(FeatureId, false));
        if (RuleLog.Take("WaterFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("WaterFeature.Stop:5", RuleLog.StatusSeconds,
                $"WaterFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }
}
