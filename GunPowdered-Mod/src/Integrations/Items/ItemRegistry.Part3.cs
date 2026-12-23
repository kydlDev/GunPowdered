// ItemRegistry.Part3.cs - more members of ItemRegistry (class split: no class over 500 lines)

using System;
using System.Collections.Generic;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Infrastructure;
using GunPowdered.Features.Dynamite.Infrastructure;
using GunPowdered.Features.ExplosiveArrows.Infrastructure;
using GunPowdered.Features.Grenades.Infrastructure;
using GunPowdered.Features.Gunpowder.Infrastructure;
using GunPowdered.Features.MobileCannon.Infrastructure;
using GunPowdered.Features.Musket.Infrastructure;
using GunPowdered.Features.Saltpeter.Infrastructure;
using GunPowdered.Features.Water.Infrastructure;
using GunPowdered.Integrations.KyRegistry;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Integrations.Items;

internal static partial class ItemRegistry
{
    // The Enable switch of each feature, read at call time.
    private static bool IsOn(string featureId)
    {
        if (RuleLog.Due("FeatureSet.IsOn", RuleLog.StatusSeconds))
        {
            ModLog.Every("FeatureSet.IsOn", RuleLog.StatusSeconds,
                $"FeatureSet.IsOn(featureId={RuleLog.Shown(featureId)})");
        }

        switch (featureId)
        {
            case "guano":
            {
                bool isOn = ModSettings.FeatureOn(ModSettings.EnableGuano);
                if (RuleLog.Due("FeatureSet.IsOn:137", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:159", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns {isOn} (line 159)");
                }

                return isOn;
            }
            case "water":
            {
                bool isOnResult = ModSettings.FeatureOn(ModSettings.EnableWater);
                if (RuleLog.Due("FeatureSet.IsOn:138", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:160", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns {isOnResult} (line 160)");
                }

                return isOnResult;
            }
            case "saltpeter":
            {
                bool featureOnResult = ModSettings.FeatureOn(ModSettings.EnableSaltpeter);
                if (RuleLog.Due("FeatureSet.IsOn:139", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:161", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns {featureOnResult} (line 161)");
                }

                return featureOnResult;
            }
            case "sulfur":
            {
                bool featureOnValue = ModSettings.FeatureOn(ModSettings.EnableSulfur);
                if (RuleLog.Due("FeatureSet.IsOn:140", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:162", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns {featureOnValue} (line 162)");
                }

                return featureOnValue;
            }
            case "gunpowder":
            {
                bool featureOn2 = ModSettings.FeatureOn(ModSettings.EnableGunpowder);
                if (RuleLog.Due("FeatureSet.IsOn:141", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:163", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns {featureOn2} (line 163)");
                }

                return featureOn2;
            }
            case "grenades":
            {
                bool featureOn3 = ModSettings.FeatureOn(ModSettings.EnableGrenades);
                if (RuleLog.Due("FeatureSet.IsOn:142", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:164", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns {featureOn3} (line 164)");
                }

                return featureOn3;
            }
            case "cannon":
            {
                bool featureOn4 = ModSettings.FeatureOn(ModSettings.EnableCannon);
                if (RuleLog.Due("FeatureSet.IsOn:143", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:165", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns {featureOn4} (line 165)");
                }

                return featureOn4;
            }
            case "musket":
            {
                bool featureOn5 = ModSettings.FeatureOn(ModSettings.EnableMusket);
                if (RuleLog.Due("FeatureSet.IsOn:144", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:166", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns {featureOn5} (line 166)");
                }

                return featureOn5;
            }
            case "arrows":
            {
                bool featureOn6 = ModSettings.FeatureOn(ModSettings.EnableExplosiveArrows);
                if (RuleLog.Due("FeatureSet.IsOn:145", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:167", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns {featureOn6} (line 167)");
                }

                return featureOn6;
            }
            case "dynamite":
            {
                bool featureOn7 = ModSettings.FeatureOn(ModSettings.EnableDynamite);
                if (RuleLog.Due("FeatureSet.IsOn:146", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:168", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns {featureOn7} (line 168)");
                }

                return featureOn7;
            }
            case "mobilecannon":
            {
                bool featureOn8 = ModSettings.FeatureOn(ModSettings.EnableCannon);
                if (RuleLog.Due("FeatureSet.IsOn:147", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:169", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns {featureOn8} (line 169)");
                }

                return featureOn8;
            } // one switch for both cannon types
            default:
            {
                if (RuleLog.Due("FeatureSet.IsOn:148", RuleLog.StatusSeconds))
                {
                    ModLog.Every("FeatureSet.IsOn:170", RuleLog.StatusSeconds,
                        $"FeatureSet.IsOn: returns false (line 170) - featureId={RuleLog.Shown(featureId)}");
                }

                return false;
            }
        }
    }
}
