// ExampleFeature.cs - EXAMPLE feature (template; replace / rename). The adapter: wires the handler + ...

using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Example.Application;
using GunPowdered.Features.Example.Domain;
using GunPowdered.Features.Example.Execution;
using GunPowdered.Presentation.Hub.Registration;
using GunPowdered.Presentation.Hub.ViewModels;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Features.Example.Infrastructure;

/// <summary>
///     EXAMPLE feature (template; replace / rename). The adapter: wires the handler + executor once, owns the game-side
///     state, and on Start / Stop adds / removes everything it contributes (here: its KY hub tab). Gate: Enable Mod
///     only (a mod with several features gives each one its own [General] Enable &lt;Feature&gt; and passes it to
///     ModSettings.FeatureOn).
/// </summary>
internal sealed class ExampleFeature : IFeature
{
    internal const string FeatureId = "example";
    private readonly DependencyRegistry _deps;

    internal ExampleFeature(DependencyRegistry deps)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExampleFeature.ExampleFeature(deps={RuleLog.Shown(deps)})");
        }

        _deps = deps;
        var executor = new ExampleValueExecutor(new LocalOwnership(), SetValue); // method group bound once
        deps.Commands.Register(new SetExampleValueHandler(executor, deps.Trace));
        Instance = this;
    }

    /// The current example value (state of this feature). Test hooks read it.
    internal float Value { get; private set; } = ExampleRules.Default;

    internal static ExampleFeature Instance { get; private set; }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool isEnabledResult = ModSettings.FeatureOn(null);
        if (RuleLog.Due("ExampleFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("ExampleFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"ExampleFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool tab = HubTabs.AddExampleTab(() => ExamplePageModel.Build(this, _deps.Commands));
        ModLog.State("example feature", "stopped", "started", "value " + Value + ", hub tab added " + tab);
        return tab;
    }

    public bool Stop()
    {
        bool gone = HubTabs.RemoveExampleTab();
        ModLog.State("example feature", "started", "stopped", "hub tab removed " + gone);
        return gone;
    }

    // PROJECT_RULES 28: a state change is written with ModLog.State (old, new, why); it goes to the debug log AND to
    // KydlCore's flight recorder, whose dump after a failure shows it even with the debug log off. A choice is
    // ModLog.Decision(what, outcome, inputs); per-frame code writes ModLog.Every(key, seconds, status); a creature the
    // mod drives is tracked with FlightRecorder.Track(creature, label, () => state).
    private void SetValue(float value)
    {
        ModLog.State("example value", Value.ToString("0.##"), value.ToString("0.##"),
            "SetExampleValue command, owner checked");
        Value = value;
    }
}
