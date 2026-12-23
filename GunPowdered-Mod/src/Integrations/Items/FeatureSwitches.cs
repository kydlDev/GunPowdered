// FeatureSwitches.cs - which setting switches which feature on

using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using GunPowdered.Configuration;
using GunPowdered.Core;
using KydlCore.Common;

namespace GunPowdered.Integrations.Items;

/// <summary>The Enable switch of each feature by its id, read at call time.</summary>
internal static class FeatureSwitches
{
    private static readonly Dictionary<string, Func<ConfigEntry<bool>>> Switches = new()
    {
        { "guano", () => ModSettings.EnableGuano },
        { "water", () => ModSettings.EnableWater },
        { "saltpeter", () => ModSettings.EnableSaltpeter },
        { "sulfur", () => ModSettings.EnableSulfur },
        { "gunpowder", () => ModSettings.EnableGunpowder },
        { "grenades", () => ModSettings.EnableGrenades },
        { "cannon", () => ModSettings.EnableCannon },
        { "mobilecannon", () => ModSettings.EnableCannon }, // one switch for both cannon types
        { "musket", () => ModSettings.EnableMusket },
        { "arrows", () => ModSettings.EnableExplosiveArrows },
        { "dynamite", () => ModSettings.EnableDynamite }
    };

    /// <summary>True when the feature is on; false for an id nobody knows.</summary>
    internal static bool IsOn(string featureId)
    {
        bool known = Switches.TryGetValue(featureId, out Func<ConfigEntry<bool>> entry);
        bool on = known && ModSettings.FeatureOn(entry());
        if (RuleLog.Due("FeatureSwitches.IsOn", RuleLog.StatusSeconds))
        {
            ModLog.Every("FeatureSwitches.IsOn", RuleLog.StatusSeconds,
                $"FeatureSwitches.IsOn: {featureId}, known {known}, returns {on}");
        }

        return on;
    }
}
