// DynamiteFeature.cs - Dynamite (D-045 item 6, D-076): the item, cloned from a vanilla placeholder by the ...

using System;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Features.Dynamite.Infrastructure;

/// <summary>
///     Dynamite (D-045 item 6, D-076): the item, cloned from a vanilla placeholder by the ItemRegistry. This adapter
///     queues it and turns its recipe on and off with [General] Enable Dynamite. Setting it down, lighting it with a
///     Torch, the blast and the crater: DynamiteSetup / DynamiteCharge (D-100).
/// </summary>
internal sealed class DynamiteFeature : IFeature
{
    internal const string FeatureId = "dynamite";
    private readonly FeatureLifecycle _lifecycle = new(FeatureId, () => ModSettings.EnableDynamite);

    internal DynamiteFeature()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteFeature.DynamiteFeature - tick {Environment.TickCount}");
        }

        ItemRegistry.Register(FeatureId, ItemCatalog.Dynamite,
            // D-124: the pack shares the dynamite switch (Agent-10: it was never registered, so it did not exist in
            // game)
            ItemCatalog.DeepNorthPack);
    }

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Take("DynamiteFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"DynamiteFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => ItemRegistry.SetEnabled(FeatureId, true));
        if (RuleLog.Take("DynamiteFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteFeature.Start:3", RuleLog.StatusSeconds,
                $"DynamiteFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        bool stopResult = _lifecycle.Stop(() => ItemRegistry.SetEnabled(FeatureId, false));
        if (RuleLog.Take("DynamiteFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteFeature.Stop:5", RuleLog.StatusSeconds,
                $"DynamiteFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }
}
