// GrenadesFeature.cs - The Spiked Grenade (D-045 item 1, D-047): the item (cloned from the Ooze Bomb for its ...

using System;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using KydlCore.Core;
using Object = UnityEngine.Object;

namespace GunPowdered.Features.Grenades.Infrastructure;

/// <summary>
///     The Spiked Grenade (D-045 item 1, D-047): the item (cloned from the Ooze Bomb for its throw), its own flight and
///     blast prefabs (GrenadeSetup) and the throwing arc (ThrowArcView). [General] Enable Grenades turns the recipe and
///     the arc on and off at once.
/// </summary>
internal sealed class GrenadesFeature : IFeature
{
    internal const string FeatureId = "grenades";
    private readonly FeatureLifecycle _lifecycle = new(FeatureId, () => ModSettings.EnableGrenades);
    private ThrowArcView _view;

    internal GrenadesFeature()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"GrenadesFeature.GrenadesFeature - tick {Environment.TickCount}");
        }

        ItemRegistry.Register(FeatureId, ItemCatalog.SpikedGrenade);
    }

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Take("GrenadesFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadesFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"GrenadesFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => Switch(true));
        if (RuleLog.Take("GrenadesFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadesFeature.Start:3", RuleLog.StatusSeconds,
                $"GrenadesFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        bool stopResult = _lifecycle.Stop(() => Switch(false));
        if (RuleLog.Take("GrenadesFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadesFeature.Stop:5", RuleLog.StatusSeconds,
                $"GrenadesFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }

    // the item switch and the arc view both always run (no short-circuit): a failed item switch must not leave the arc
    // view in the old state
    private bool Switch(bool on)
    {
        bool items = ItemRegistry.SetEnabled(FeatureId, on);
        bool arc = ShowArc(on);
        ModLog.Verbose("GrenadesFeature: switched " + (on ? "on" : "off") + ", items " + items + ", arc view " + arc);
        return items && arc;
    }

    // the arc view lives while the feature runs (it also checks the switch itself every frame)
    private bool ShowArc(bool on)
    {
        if (on && _view == null)
        {
            _view = ThrowArcView.Create();
        }
        else if (!on && _view != null)
        {
            Object.Destroy(_view.gameObject);
            _view = null;
        }
        else
        {
            // nothing else to do for this case
        }

        ModLog.Verbose("GrenadesFeature: arc view " + (on ? "made" : "removed"));
        return on ? _view != null : _view == null;
    }
}
