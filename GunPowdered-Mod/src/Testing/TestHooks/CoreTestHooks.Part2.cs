// CoreTestHooks.Part2.cs - more members of CoreTestHooks (class split: no class over 500 lines)

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Water.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

internal static partial class CoreTestHooks
{
    /// Removes loose items of a prefab within 30 m of the player (leftovers of an earlier test on the same arena spot:
    /// the lab's clearArea left them, run core3). Returns how many stacks were removed.
    [TestHook("GunPowdered.clearLoose")]
    private static int ClearLoose(string prefab)
    {
        Player p = Player.m_localPlayer;
        if (p == null || ZNetScene.instance == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CoreTestHooks.ClearLoose: returns -1 because p == null || ZNetScene.instance == null (line 190)");
            }

            return -1;
        }

        int removed = 0;
        foreach (ItemDrop d in Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None))
        {
            ZNetView view = d != null ? d.GetComponent<ZNetView>() : null;
            if (view == null || !view.IsValid() || Utils.GetPrefabName(d.gameObject) != prefab ||
                Vector3.Distance(d.transform.position, p.transform.position) > NearMetres)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "CoreTestHooks.ClearLoose: skips to the next item (continue) because view == null || " +
                            "!view.IsValid() || Utils.GetPrefabName(d.gameObject) != prefab || " +
                            "Vector3.Distance(d.transform.position, p.transform.position) > 30f (line 195)");
                }

                continue;
            }

            if (!view.IsOwner())
            {
                view.ClaimOwnership();
            }

            ZNetScene.instance.Destroy(d.gameObject);
            removed++;
        }

        ModLog.Verbose("CoreTestHooks: removed " + removed + " loose stack(s) of " + prefab);
        return removed;
    }

    /// Refill test: runs the deposit's own respawn check now (the game runs it about once a minute) after the test
    /// moved world time on with the `skiptime` command. Returns "empty" or "refilled" (or why it could not check); logs
    /// the time since the pick against the respawn time. (Moving the pick time back instead fails in a young world: the
    /// game builds a DateTime from it, which throws below 0 ticks; run extra1.)
    [TestHook("GunPowdered.depositRespawnCheck")]
    private static string DepositRespawnCheck(GameObject target)
    {
        Pickable pick = target != null ? target.GetComponentInChildren<Pickable>() : null;
        ZNetView view = pick != null ? pick.GetComponent<ZNetView>() : null;
        if (pick == null || view == null || !view.IsValid() || ZNet.instance == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CoreTestHooks.DepositRespawnCheck: returns \"no deposit\" because pick == null || view == null " +
                        "|| !view.IsValid() || ZNet.instance == null (line 212)");
            }

            return "no deposit";
        }

        if (!view.IsOwner())
        {
            view.ClaimOwnership();
        }

        try
        {
            AccessTools.Method(typeof(Pickable), "UpdateRespawn").Invoke(pick, null);
        }
        catch (TargetInvocationException e)
        {
            ModLog.Warn("CoreTestHooks: deposit respawn check threw " + e.InnerException);
            return "check threw " + (e.InnerException != null
                ? e.InnerException.GetType().Name + ": " + e.InnerException.Message
                : e.Message);
        }

        bool picked = view.GetZDO().GetBool(ZDOVars.s_picked);
        long pickedAt = view.GetZDO().GetLong(ZDOVars.s_pickedTime);
        double minutes = pickedAt > 1 ? TimeSpan.FromTicks(ZNet.instance.GetTime().Ticks - pickedAt).TotalMinutes : -1d;
        ModLog.Verbose("CoreTestHooks: deposit " + target.name + " picked " + minutes.ToString("0.0") +
                       " min ago, respawn after "
                       + pick.m_respawnTimeMinutes.ToString("0") + " min -> " + (picked ? "empty" : "refilled"));
        string depositRespawnCheckResult = picked ? "empty" : "refilled";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CoreTestHooks.DepositRespawnCheck: returns {depositRespawnCheckResult} (line 228)");
        }

        return depositRespawnCheckResult;
    }
}
