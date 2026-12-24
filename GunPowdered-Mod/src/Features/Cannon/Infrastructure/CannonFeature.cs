// CannonFeature.cs - The mounted Hand Cannon (D-051, D-052, D-053): the Cannon item, the Cannon Ball and ...

using System;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     The mounted Hand Cannon (D-051, D-052, D-053): the Cannon item, the Cannon Ball and the Cannon Stock it is
///     mounted on. The items and the piece are cloned from vanilla placeholders by the ItemRegistry; this adapter
///     queues them and turns their recipes and the piece on and off with [General] Enable Cannons (shared with the
///     Mobile Cannon). The behaviour (mounting, loading at the muzzle, aiming, the torch fuse, the flight) comes with
///     the next T-009b stages.
/// </summary>
internal sealed class CannonFeature : IFeature
{
    internal const string FeatureId = "cannon";
    private readonly FeatureLifecycle _lifecycle = new(FeatureId, () => ModSettings.EnableCannon);

    internal CannonFeature()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonFeature.CannonFeature - tick {Environment.TickCount}");
        }

        ItemRegistry.Register(FeatureId, ItemCatalog.CannonBall, ItemCatalog.Cannon, ItemCatalog.CannonStock);
    }

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Take("CannonFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"CannonFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => ItemRegistry.SetEnabled(FeatureId, true));
        if (RuleLog.Take("CannonFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonFeature.Start:3", RuleLog.StatusSeconds,
                $"CannonFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        bool stopResult = _lifecycle.Stop(() => ItemRegistry.SetEnabled(FeatureId, false));
        if (RuleLog.Take("CannonFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonFeature.Stop:5", RuleLog.StatusSeconds,
                $"CannonFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }
}
