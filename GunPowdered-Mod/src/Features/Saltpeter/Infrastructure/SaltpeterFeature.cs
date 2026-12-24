// SaltpeterFeature.cs - Saltpeter: the Leaching Station (LeachingVatRules, D-024) and the Saltpeter item. The ...

using System;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Features.Saltpeter.Infrastructure;

/// <summary>
///     Saltpeter: the Leaching Station (LeachingVatRules, D-024) and the Saltpeter item. The items, pieces and deposits
///     are cloned from vanilla placeholders by the ItemRegistry; this adapter queues them and turns their recipes and
///     pieces on and off with the feature switch. The behaviour (what the pieces do in the world) comes with PLAN
///     T-007.
/// </summary>
internal sealed class SaltpeterFeature : IFeature
{
    internal const string FeatureId = "saltpeter";
    private readonly FeatureLifecycle _lifecycle = new(FeatureId, () => ModSettings.EnableSaltpeter);

    internal SaltpeterFeature()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SaltpeterFeature.SaltpeterFeature - tick {Environment.TickCount}");
        }

        ItemRegistry.Register(FeatureId, ItemCatalog.Saltpeter, ItemCatalog.LeachingVat, ItemCatalog.LeachBarrel,
            ItemCatalog.SettlingTank, ItemCatalog.BlackMetalBoiler, ItemCatalog.DvergrDripPipes,
            ItemCatalog.FlametalHeater);
    }

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Take("SaltpeterFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("SaltpeterFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"SaltpeterFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => ItemRegistry.SetEnabled(FeatureId, true));
        if (RuleLog.Take("SaltpeterFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("SaltpeterFeature.Start:3", RuleLog.StatusSeconds,
                $"SaltpeterFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        bool stopResult = _lifecycle.Stop(() => ItemRegistry.SetEnabled(FeatureId, false));
        if (RuleLog.Take("SaltpeterFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("SaltpeterFeature.Stop:5", RuleLog.StatusSeconds,
                $"SaltpeterFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }
}
