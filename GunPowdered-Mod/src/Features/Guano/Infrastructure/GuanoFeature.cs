// GuanoFeature.cs - Bat guano: deposits in caves (rolled by GuanoDepositRules), and the Bat Guano item ...

using System;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;

namespace GunPowdered.Features.Guano.Infrastructure;

/// <summary>
///     Bat guano: deposits in caves (rolled by GuanoDepositRules), and the Bat Guano item (deposits are mined with a
///     pickaxe). The items, pieces and deposits are cloned from vanilla placeholders by the ItemRegistry; this adapter
///     queues them and turns their recipes and pieces on and off with the feature switch. The behaviour (what the
///     pieces do in the world) comes with PLAN T-007.
/// </summary>
internal sealed class GuanoFeature : IFeature
{
    internal const string FeatureId = "guano";
    private readonly FeatureLifecycle _lifecycle = new(FeatureId, () => ModSettings.EnableGuano);

    internal GuanoFeature()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"GuanoFeature.GuanoFeature - tick {System.Environment.TickCount}");
        }

        ItemRegistry.Register(FeatureId, ItemCatalog.BatGuano, ItemCatalog.GuanoDeposit);
        KyPrefabs.VanillaPrefabsAvailable += AttachCaveClaim;
    }

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Take("GuanoFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("GuanoFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"GuanoFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => ItemRegistry.SetEnabled(FeatureId, true));
        if (RuleLog.Take("GuanoFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("GuanoFeature.Start:3", RuleLog.StatusSeconds,
                $"GuanoFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        bool stopResult = _lifecycle.Stop(() => ItemRegistry.SetEnabled(FeatureId, false));
        if (RuleLog.Take("GuanoFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("GuanoFeature.Stop:5", RuleLog.StatusSeconds,
                $"GuanoFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }

    // D-036: every location proxy gets the part that decides who fills a cave with guano (always attached; it does
    // nothing until a player asks)
    private static void AttachCaveClaim(object sender, EventArgs e)
    {
        KyPrefabs.VanillaPrefabsAvailable -= AttachCaveClaim;
        GameObject proxy = KyPrefabs.Get("LocationProxy");
        bool added = proxy != null &&
                     (proxy.GetComponent<CaveClaim>() != null || proxy.AddComponent<CaveClaim>() != null);
        ModLog.Verbose("GuanoFeature: CaveClaim on the LocationProxy prefab " +
                       (added ? "added" : "NOT added (prefab " + (proxy != null) + ")"));
    }
}
