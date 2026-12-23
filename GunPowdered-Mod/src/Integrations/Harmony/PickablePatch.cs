// PickablePatch.cs - Bat Guano deposits and Sulfurous Mud both need a pickaxe in hand (user, 2026-11-18: no ...

// kydl:read-only-observer - Humanoid here is only the player who picks; no creature is moved, commanded or spawned

using System;
using GunPowdered.Core;
using GunPowdered.Features.Guano.Domain;
using GunPowdered.Features.Sulfur.Domain;
using GunPowdered.Integrations.Valheim;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     Bat Guano deposits and Sulfurous Mud both need a pickaxe in hand (user, 2026-11-18: no special guano tool). The
///     amount a deposit gives is the one stored in its ZDO when it was placed; a deposit without one (Bat Swamp
///     vegetation, placed by the game) rolls it at the first pick and stores it.
/// </summary>
internal static class PickablePatch
{
    internal static bool IsGuano(Pickable p)
    {
        bool isGuanoResult = Utils.GetPrefabName(p.gameObject) == GunPowderedPrefabs.GuanoDeposit;
        if (RuleLog.Take("PickablePatch.IsGuano:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("PickablePatch.IsGuano:1", RuleLog.StatusSeconds,
                $"PickablePatch.IsGuano: returns {RuleLog.Shown(isGuanoResult)}");
        }

        return isGuanoResult;
    }

    internal static bool IsMud(Pickable p)
    {
        bool isMudResult = Utils.GetPrefabName(p.gameObject) == GunPowderedPrefabs.SulfurousMud;
        if (RuleLog.Take("PickablePatch.IsMud:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("PickablePatch.IsMud:3", RuleLog.StatusSeconds,
                $"PickablePatch.IsMud: returns {RuleLog.Shown(isMudResult)}");
        }

        return isMudResult;
    }

    private static bool HoldsPickaxe(Humanoid user, Pickable deposit)
    {
        ItemDrop.ItemData held = user.GetCurrentWeapon();
        bool ok = held != null && held.m_shared.m_skillType == Skills.SkillType.Pickaxes;
        ModLog.Decision("deposit tool check", ok ? "pick allowed" : "refused, no pickaxe",
            Utils.GetPrefabName(deposit.gameObject) + ", held " +
            (held != null ? held.m_shared.m_name + " (" + held.m_shared.m_skillType + ")" : "nothing"));
        return ok;
    }

    /// <summary>Sets what this pick gives: the stored amount, or nothing while the deposit is not full.</summary>
    private static void Give(Pickable deposit, ZDO zdo, bool guano)
    {
        int amount = AmountOf(zdo, guano);
        bool full = !zdo.GetBool(ZDOVars.s_picked);
        deposit.m_amount = DepositRefill.Gives(full, amount);
        string what = guano ? "Bat Guano" : "Sulfur";
        ModLog.Decision("deposit picked", full ? $"{amount} {what}" : "nothing, not full",
            Utils.GetPrefabName(deposit.gameObject) + " at " + deposit.transform.position.ToString("0"));
    }

    private static int AmountOf(ZDO zdo, bool guano)
    {
        int amount = zdo.GetInt(DepositSpawner.KeyAmount);
        bool roll = amount < 1;
        if (roll)
        {
            amount = guano
                ? GuanoDepositRules.GatherablesPerDeposit(CaveKind.SwampBatArea, () => Random.value)
                : SulfurRules.Amount(SulfurSource.SulfurousMud, () => Random.value);
            zdo.Set(DepositSpawner.KeyAmount, amount);
        }

        ModLog.Verbose($"PickablePatch.AmountOf: guano {guano}, rolled now {roll}, returns {amount}");
        return amount;
    }

    [HarmonyPatch(typeof(Pickable), nameof(Pickable.Interact))]
    internal static class RequireTool
    {
        // __args[0] is the humanoid that interacts (the parameter list is read by position)
        [HarmonyPrefix]
        private static bool Prefix(Pickable __instance, object[] __args, ref bool __result)
        {
            try
            {
                Humanoid user = __args != null && __args.Length > 0 ? __args[0] as Humanoid : null;
                bool ours = user != null && (IsGuano(__instance) || IsMud(__instance));
                bool allowed = !ours || HoldsPickaxe(user, __instance);
                if (!allowed)
                {
                    user.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_need_pickaxe"));
                    __result = false;
                }

                if (RuleLog.Take("RequireTool.Prefix", RuleLog.StatusSeconds))
                {
                    ModLog.Every("RequireTool.Prefix", RuleLog.StatusSeconds,
                        $"RequireTool.Prefix: {__instance.name}, one of our deposits {ours}, returns {allowed}");
                }

                return allowed;
            }
            catch (MissingReferenceException e)
            {
                ModLog.Warn(
                    "PickablePatch.RequireTool: MissingReferenceException - a destroyed Unity object was used - " +
                    e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
                return true;
            }
            catch (Exception e)
            {
                ModLog.Warn("PickablePatch.RequireTool: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(Pickable), "RPC_Pick")]
    internal static class SetAmount
    {
        // runs on the machine that owns the deposit, just before the game drops the items
        [HarmonyPrefix]
        private static void Prefix(Pickable __instance)
        {
            try
            {
                bool guano = IsGuano(__instance);
                ZNetView view = guano || IsMud(__instance) ? __instance.GetComponent<ZNetView>() : null;
                bool ours = view != null && view.IsValid();
                if (ours)
                {
                    Give(__instance, view.GetZDO(), guano);
                }

                if (RuleLog.Take("SetAmount.Prefix", RuleLog.StatusSeconds))
                {
                    ModLog.Every("SetAmount.Prefix", RuleLog.StatusSeconds,
                        $"SetAmount.Prefix: {__instance.name}, one of our deposits {ours}");
                }
            }
            catch (MissingReferenceException e)
            {
                ModLog.Warn(
                    "PickablePatch.SetAmount: MissingReferenceException - a destroyed Unity object was used - " +
                    e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
            catch (Exception e)
            {
                ModLog.Warn("PickablePatch.SetAmount: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
        }
    }
}
