// SulfurDropPatch.cs - Blob (prefab Blob) and Oozer (prefab BlobElite) can drop 1-2 extra sulfur (D-016: 10 % ...

using System;
using System.Collections.Generic;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Sulfur.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     Blob (prefab Blob) and Oozer (prefab BlobElite) can drop 1-2 extra sulfur (D-016: 10 % chance each, a Tunable);
///     the Writhan (prefab Writhan) 3-5 (D-146: 20 % chance, its own Tunable). The game builds the loot list in
///     CharacterDrop.GenerateDropList on the client that owns the creature, so the roll needs no extra network code:
///     the list is dropped as usual.
/// </summary>
[HarmonyPatch(typeof(CharacterDrop), nameof(CharacterDrop.GenerateDropList))]
internal static class SulfurDropPatch
{
    private const string BlobPrefab = "Blob";
    private const string OozerPrefab = "BlobElite";
    private const string WrithanPrefab = "Writhan"; // D-146: Ashlands, 20 % chance of 3-5 sulfur

    [HarmonyPostfix]
    private static void Postfix(CharacterDrop __instance, ref List<KeyValuePair<GameObject, int>> __result)
    {
        try
        {
            if (!ModSettings.FeatureOn(ModSettings.EnableSulfur) || __result == null || __instance == null)
            {
                if (RuleLog.Due("SulfurDropPatch.Postfix:28", RuleLog.StatusSeconds))
                {
                    ModLog.Every("SulfurDropPatch.Postfix:28", RuleLog.StatusSeconds,
                        "SulfurDropPatch.Postfix: returns because !ModSettings.FeatureOn(ModSettings.EnableSulfur) " +
                            "|| __result == null || __instance == null (line 28)");
                }

                return;
            }

            SulfurSource? source = SourceOf(Utils.GetPrefabName(__instance.gameObject));
            if (source == null)
            {
                if (RuleLog.Due("SulfurDropPatch.Postfix:30", RuleLog.StatusSeconds))
                {
                    ModLog.Every("SulfurDropPatch.Postfix:30", RuleLog.StatusSeconds,
                        $"SulfurDropPatch.Postfix: returns because source == null (line 30) - " +
                            $"__instance={RuleLog.Shown(__instance)}, __result={RuleLog.Shown(__result)}, " +
                            $"source={RuleLog.Shown(source)}");
                }

                return;
            }

            double chance = SulfurRules.KillChance(source.Value, ModSettings.KillSulfurChance.Value,
                ModSettings.WrithanSulfurChance.Value);
            if (!Roll.Chance(chance, Random.value))
            {
                ModLog.Decision("sulfur drop", "none",
                    Utils.GetPrefabName(__instance.gameObject) + ", chance " + chance);
                return;
            }

            GameObject sulfur = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(ItemCatalog.Sulfur) : null;
            if (sulfur == null)
            {
                ModLog.Warn($"SulfurDropPatch: the Sulfur prefab was not found - " +
                    $"__instance={RuleLog.Shown(__instance)}, __result={RuleLog.Shown(__result)}");
                return;
            }

            int amount = SulfurRules.Amount(source.Value, () => Random.value);
            __result.Add(new KeyValuePair<GameObject, int>(sulfur, amount));
            ModLog.Decision("sulfur drop", amount + " Sulfur", source.Value + " killed");
        }
        catch (NullReferenceException e)
        {
            ModLog.Warn("SulfurDropPatch: NullReferenceException - an object it used is not set or was taken away - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("SulfurDropPatch: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("SulfurDropPatch: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
    }

    /// <summary>Which sulfur source this creature prefab is, or null when it is no Blob, Oozer or Writhan.</summary>
    internal static SulfurSource? SourceOf(string prefabName)
    {
        if (RuleLog.Due("SulfurDropPatch.SourceOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("SulfurDropPatch.SourceOf", RuleLog.StatusSeconds,
                $"SulfurDropPatch.SourceOf(prefabName={RuleLog.Shown(prefabName)})");
        }

        if (prefabName == BlobPrefab)
        {
            SulfurSource? sourceOfResult2 = SulfurSource.Blob;
            if (RuleLog.Due("SulfurDropPatch.SourceOf:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("SulfurDropPatch.SourceOf:1", RuleLog.StatusSeconds,
                    $"SulfurDropPatch.SourceOf: returns {RuleLog.Shown(sourceOfResult2)} because prefabName == " +
                        $"BlobPrefab");
            }

            return sourceOfResult2;
        }

        if (prefabName == OozerPrefab)
        {
            SulfurSource sourceOf = SulfurSource.Oozer;
            if (RuleLog.Due("SulfurDropPatch.SourceOf:64", RuleLog.StatusSeconds))
            {
                ModLog.Every("SulfurDropPatch.SourceOf:64", RuleLog.StatusSeconds,
                    $"SulfurDropPatch.SourceOf: returns {sourceOf} because prefabName == OozerPrefab (line 64)");
            }

            return sourceOf;
        }

        if (prefabName == WrithanPrefab)
        {
            SulfurSource sourceOfResult = SulfurSource.Writhan;
            if (RuleLog.Due("SulfurDropPatch.SourceOf:65", RuleLog.StatusSeconds))
            {
                ModLog.Every("SulfurDropPatch.SourceOf:65", RuleLog.StatusSeconds,
                    $"SulfurDropPatch.SourceOf: returns {sourceOfResult} because prefabName == WrithanPrefab (line " +
                        $"65)");
            }

            return sourceOfResult;
        }

        if (RuleLog.Due("SulfurDropPatch.SourceOf:66", RuleLog.StatusSeconds))
        {
            ModLog.Every("SulfurDropPatch.SourceOf:66", RuleLog.StatusSeconds,
                $"SulfurDropPatch.SourceOf: returns null (line 66) - prefabName={RuleLog.Shown(prefabName)}");
        }

        return null;
    }
}
