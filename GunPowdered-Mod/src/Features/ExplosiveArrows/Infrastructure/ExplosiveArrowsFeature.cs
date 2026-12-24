// ExplosiveArrowsFeature.cs - The Explosive Arrow (D-045 item 5, D-076): the item, cloned from a vanilla placeholder
// ...

using System;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Features.ExplosiveArrows.Infrastructure;

/// <summary>
///     The Explosive Arrow (D-045 item 5, D-076): the item, cloned from a vanilla placeholder by the ItemRegistry. This
///     adapter queues it and turns its recipe on and off with [General] Enable Explosive Arrows. Firing it from a bow
///     and the burst on impact come with the next T-009d stages.
/// </summary>
internal sealed class ExplosiveArrowsFeature : IFeature
{
    internal const string FeatureId = "arrows";
    private readonly FeatureLifecycle _lifecycle = new(FeatureId, () => ModSettings.EnableExplosiveArrows);

    internal ExplosiveArrowsFeature()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExplosiveArrowsFeature.ExplosiveArrowsFeature - tick {Environment.TickCount}");
        }

        ItemRegistry.Register(FeatureId, ItemCatalog.ExplosiveArrow);
    }

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Take("ExplosiveArrowsFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("ExplosiveArrowsFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"ExplosiveArrowsFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => ItemRegistry.SetEnabled(FeatureId, true));
        if (RuleLog.Take("ExplosiveArrowsFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("ExplosiveArrowsFeature.Start:3", RuleLog.StatusSeconds,
                $"ExplosiveArrowsFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        bool stopResult = _lifecycle.Stop(() => ItemRegistry.SetEnabled(FeatureId, false));
        if (RuleLog.Take("ExplosiveArrowsFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("ExplosiveArrowsFeature.Stop:5", RuleLog.StatusSeconds,
                $"ExplosiveArrowsFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }
}
