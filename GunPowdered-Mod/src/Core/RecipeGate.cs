// RecipeGate.cs - Whether a recipe of the mod is on: its feature switch, and the world key it waits for ...

using System;

namespace GunPowdered.Core;

/// <summary>
///     Whether a recipe of the mod is on: its feature switch, and the world key it waits for (D-108: the Deep North
///     Dynamite Pack after Fader). Pure, so the unit tests check it; ItemRegistry puts the answer on the recipe before
///     the game lists or discovers recipes (RecipeGatePatch).
/// </summary>
public static class RecipeGate
{
    /// <summary>
    ///     True when the feature is on and the key is either not needed or set. A missing key check (null) counts as
    ///     "not set".
    /// </summary>
    public static bool IsOn(bool featureOn, string requiredKey, Func<string, bool> hasKey)
    {
        if (RuleLog.Take("RecipeGate.IsOn", RuleLog.StatusSeconds))
        {
            RuleLog.Every("RecipeGate.IsOn", RuleLog.StatusSeconds,
                $"RecipeGate.IsOn(featureOn={RuleLog.Shown(featureOn)}, requiredKey={RuleLog.Shown(requiredKey)}, " +
                    $"hasKey={RuleLog.Shown(hasKey)})");
        }

        if (!featureOn)
        {
            if (RuleLog.Take("RecipeGate.IsOn:1", RuleLog.StatusSeconds))
            {
                RuleLog.Every("RecipeGate.IsOn:1", RuleLog.StatusSeconds,
                    $"RecipeGate.IsOn: returns false because !featureOn - featureOn={RuleLog.Shown(featureOn)}, " +
                        $"requiredKey={RuleLog.Shown(requiredKey)}, hasKey={RuleLog.Shown(hasKey)}");
            }

            return false;
        }

        if (string.IsNullOrEmpty(requiredKey))
        {
            if (RuleLog.Take("RecipeGate.IsOn:16", RuleLog.StatusSeconds))
            {
                RuleLog.Every("RecipeGate.IsOn:16", RuleLog.StatusSeconds,
                    $"RecipeGate.IsOn: returns true because string.IsNullOrEmpty(requiredKey) (line 16) - " +
                        $"featureOn={RuleLog.Shown(featureOn)}, requiredKey={RuleLog.Shown(requiredKey)}, " +
                        $"hasKey={RuleLog.Shown(hasKey)}");
            }

            return true;
        }

        bool isOn = hasKey != null && hasKey(requiredKey);
        if (RuleLog.Take("RecipeGate.IsOn:17", RuleLog.StatusSeconds))
        {
            RuleLog.Every("RecipeGate.IsOn:17", RuleLog.StatusSeconds, $"RecipeGate.IsOn: returns {isOn} (line 17)");
        }

        return isOn;
    }
}
