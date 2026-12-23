// FeatureLifecycle.cs - What every GunPowdered feature adapter shares, by composition (the architecture test ...

using System;
using BepInEx.Configuration;
using GunPowdered.Configuration;
using GunPowdered.Core;
using KydlCore.Common;

namespace GunPowdered.Bootstrap;

/// <summary>
///     What every GunPowdered feature adapter shares, by composition (the architecture test wants each adapter to
///     declare <c>: IFeature</c> itself): its id, its gate (Enable Mod AND its own [General] Enable switch, read at
///     call time so a config change applies at once, PROJECT_RULES 11 / 17) and the state log lines of Start / Stop
///     (PROJECT_RULES 28). A feature passes what it adds to the game (recipes, pieces, patches, hub tabs) as the apply
///     function of <see cref="Start" /> and <see cref="Stop" />, which return the check of the state they were asked
///     for.
/// </summary>
internal sealed class FeatureLifecycle
{
    private readonly Func<ConfigEntry<bool>> _ownEnable;

    /// <param name="id">The feature id (FeatureRegistry key).</param>
    /// <param name="ownEnable">
    ///     Reads the feature's own [General] Enable switch (a function, because the entry is bound after the field
    ///     exists).
    /// </param>
    internal FeatureLifecycle(string id, Func<ConfigEntry<bool>> ownEnable)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"FeatureLifecycle.FeatureLifecycle(id={RuleLog.Shown(id)}, ownEnable={RuleLog.Shown(ownEnable)})");
        }

        Id = id;
        _ownEnable = ownEnable;
    }

    internal string Id { get; }

    internal bool IsRunning { get; private set; }

    internal bool IsEnabled()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"FeatureLifecycle.IsEnabled - tick {System.Environment.TickCount}");
        }

        return ModSettings.FeatureOn(_ownEnable());
    }

    /// <summary>
    ///     Expected outcome: true when the feature is running afterwards. <paramref name="apply" /> adds its
    ///     contributions and returns whether they are in place.
    /// </summary>
    internal bool Start(Func<bool> apply)
    {
        bool inPlace = apply();
        ModLog.State(Id + " feature", "stopped", inPlace ? "started" : "start failed",
            "Enable Mod and Enable " + Id + " are on");
        IsRunning = inPlace;
        bool startResult = IsRunning;
        if (RuleLog.Due("FeatureLifecycle.Start:45", RuleLog.StatusSeconds))
        {
            ModLog.Every("FeatureLifecycle.Start:45", RuleLog.StatusSeconds,
                $"FeatureLifecycle.Start: returns {startResult} (line 45)");
        }

        return startResult;
    }

    /// <summary>
    ///     Expected outcome: true when the feature is stopped. <paramref name="apply" /> takes its contributions away
    ///     and returns whether they are gone.
    /// </summary>
    internal bool Stop(Func<bool> apply)
    {
        bool gone = apply();
        ModLog.State(Id + " feature", "started", gone ? "stopped" : "stop failed",
            "a switch was turned off or the mod unloads");
        IsRunning = !gone;
        bool stopResult = !IsRunning;
        if (RuleLog.Due("FeatureLifecycle.Stop:54", RuleLog.StatusSeconds))
        {
            ModLog.Every("FeatureLifecycle.Stop:54", RuleLog.StatusSeconds,
                $"FeatureLifecycle.Stop: returns {stopResult} (line 54)");
        }

        return stopResult;
    }
}
