// MobileCannonFeature.cs - The Ashlands Mobile Cannon and the Asksvin Harness that tows it (D-045 item 4, D-063, ...

using System;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     The Ashlands Mobile Cannon and the Asksvin Harness that tows it (D-045 item 4, D-063, D-064, D-076): the build
///     piece and the harness item, cloned from vanilla placeholders by the ItemRegistry. This adapter queues them and
///     turns the recipe and the piece on and off with [General] Enable Cannons (shared with the Hand Cannon). Loading
///     one shot, the elevation crank, the rolling wheels and the tow joint come with the next T-009f stages.
/// </summary>
internal sealed class MobileCannonFeature : IFeature
{
    internal const string FeatureId = "mobilecannon";

    private readonly FeatureLifecycle
        _lifecycle =
            new(FeatureId,
                () => ModSettings.EnableCannon); // [General] Enable Cannons covers both cannon types (user 2026-11-19)

    internal MobileCannonFeature()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonFeature.MobileCannonFeature - tick {Environment.TickCount}");
        }

        ItemRegistry.Register(FeatureId, ItemCatalog.MobileCannon, ItemCatalog.AsksvinHarness,
            ItemCatalog.FlametalCannonBall);
    }

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Take("MobileCannonFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"MobileCannonFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => ItemRegistry.SetEnabled(FeatureId, true));
        if (RuleLog.Take("MobileCannonFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonFeature.Start:3", RuleLog.StatusSeconds,
                $"MobileCannonFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        bool stopResult = _lifecycle.Stop(() => ItemRegistry.SetEnabled(FeatureId, false));
        if (RuleLog.Take("MobileCannonFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonFeature.Stop:5", RuleLog.StatusSeconds,
                $"MobileCannonFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }
}
