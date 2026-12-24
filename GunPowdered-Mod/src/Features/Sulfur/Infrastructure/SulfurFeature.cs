// SulfurFeature.cs - Sulfur: Sulfurous Mud deposits and the Blob / Oozer drops (SulfurRules). The items, ...

using System;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Features.Sulfur.Infrastructure;

/// <summary>
///     Sulfur: Sulfurous Mud deposits and the Blob / Oozer drops (SulfurRules). The items, pieces and deposits are
///     cloned from vanilla placeholders by the ItemRegistry; this adapter queues them and turns their recipes and
///     pieces on and off with the feature switch. The behaviour (what the pieces do in the world) comes with PLAN
///     T-007.
/// </summary>
internal sealed class SulfurFeature : IFeature
{
    internal const string FeatureId = "sulfur";
    private readonly FeatureLifecycle _lifecycle = new(FeatureId, () => ModSettings.EnableSulfur);

    internal SulfurFeature()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SulfurFeature.SulfurFeature - tick {Environment.TickCount}");
        }

        ItemRegistry.Register(FeatureId, ItemCatalog.SulfurousMud);
    }

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Take("SulfurFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("SulfurFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"SulfurFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => ItemRegistry.SetEnabled(FeatureId, true));
        if (RuleLog.Take("SulfurFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("SulfurFeature.Start:3", RuleLog.StatusSeconds,
                $"SulfurFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        bool stopResult = _lifecycle.Stop(() => ItemRegistry.SetEnabled(FeatureId, false));
        if (RuleLog.Take("SulfurFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("SulfurFeature.Stop:5", RuleLog.StatusSeconds,
                $"SulfurFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }
}
