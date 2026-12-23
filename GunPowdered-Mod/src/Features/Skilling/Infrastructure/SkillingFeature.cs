// SkillingFeature.cs - D-157 (user 2026-11-23): the Explosives, Muskets and Cannons skills. The skills ...

using GunPowdered.Core;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Features.Skilling.Infrastructure;

/// <summary>
///     D-157 (user 2026-11-23): the Explosives, Muskets and Cannons skills. The skills themselves are registered once
///     in Plugin.Awake (GunSkills.Register: the game needs them before any character loads, and a skill cannot be taken
///     away while playing without losing the players' levels), so this adapter only follows [General] Enable Mod; the
///     weapons read their skill through GunSkills / SkillRules.
/// </summary>
internal sealed class SkillingFeature : IFeature
{
    internal const string FeatureId = "skills";
    private readonly FeatureLifecycle _lifecycle = new(FeatureId, () => ModSettings.EnableMod);

    public string Id => _lifecycle.Id;

    public bool IsEnabled()
    {
        bool isEnabledResult = _lifecycle.IsEnabled();
        if (RuleLog.Due("SkillingFeature.IsEnabled:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkillingFeature.IsEnabled:1", RuleLog.StatusSeconds,
                $"SkillingFeature.IsEnabled: returns {RuleLog.Shown(isEnabledResult)}");
        }

        return isEnabledResult;
    }

    public bool Start()
    {
        bool startResult = _lifecycle.Start(() => GunSkills.Register());
        if (RuleLog.Due("SkillingFeature.Start:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkillingFeature.Start:3", RuleLog.StatusSeconds,
                $"SkillingFeature.Start: returns {RuleLog.Shown(startResult)}");
        }

        return startResult;
    }

    public bool Stop()
    {
        // the skills stay registered: players keep their levels
        bool stopResult = _lifecycle.Stop(() => true);
        if (RuleLog.Due("SkillingFeature.Stop:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkillingFeature.Stop:5", RuleLog.StatusSeconds,
                $"SkillingFeature.Stop: returns {RuleLog.Shown(stopResult)}");
        }

        return stopResult;
    }
}
