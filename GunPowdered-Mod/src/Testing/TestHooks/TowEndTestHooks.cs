// TowEndTestHooks.cs - Test only: the ways a Mobile Cannon tow ends - the saddle taken off, the Asksvin ...

using System.Reflection;
using GunPowdered.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     Test only: the ways a Mobile Cannon tow ends - the saddle taken off, the Asksvin killed, the tow joint broken -
///     and the harness items they leave. Split from AsksvinTowTestHooks (class size, PROJECT_RULES 7); the Asksvin
///     itself stays there.
/// </summary>
internal static class TowEndTestHooks
{
    private const float KillFactor = 10f;
    private const float KillExtra = 10000f;
    private const float DropMetres = 8f;

    private static Vector3 _lastAnimalPos;

    /// <summary>
    ///     Takes the saddle off the lab's Asksvin with the game's own DropSaddle (as the owner's "remove saddle").
    ///     Returns "saddle dropped True/False".
    /// </summary>
    [TestHook("GunPowdered.asksvinDropSaddle")]
    private static string DropSaddle()
    {
        Tameable t = AsksvinTowTestHooks.Animal != null ? AsksvinTowTestHooks.Animal.GetComponent<Tameable>() : null;
        if (t == null || Player.m_localPlayer == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "TowEndTestHooks.DropSaddle: returns \"no asksvin\" because t == null || Player.m_localPlayer == " +
                        "null (line 21)");
            }

            return "no asksvin";
        }

        _lastAnimalPos = t.transform.position;
        MethodInfo m = AccessTools.Method(typeof(Tameable), "DropSaddle");
        object r = m.GetParameters().Length == 1
            ? m.Invoke(t, new object[] { Player.m_localPlayer.transform.position })
            : m.Invoke(t, new object[0]);
        ModLog.Info("TowEndTestHooks: saddle dropped " + r);
        return "saddle dropped " + r;
    }

    /// <summary>Kills the lab's Asksvin (a hit with no attacker, so no tame protection is in the way). Returns "dead
    /// True".</summary>
    [TestHook("GunPowdered.asksvinKill")]
    private static string Kill()
    {
        Character c = AsksvinTowTestHooks.Animal != null ? AsksvinTowTestHooks.Animal.GetComponent<Character>() : null;
        if (c == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("TowEndTestHooks.Kill: returns \"no asksvin\" because c == null (line 34)");
            }

            return "no asksvin";
        }

        _lastAnimalPos = c.transform.position;
        var hit = new HitData { m_point = c.transform.position, m_dir = Vector3.down };
        hit.m_damage.m_blunt = c.GetHealth() * KillFactor + KillExtra;
        c.Damage(hit);
        ModLog.Info("TowEndTestHooks: asksvin hit for " + hit.m_damage.m_blunt.ToString("0") + ", dead " + c.IsDead());
        return "killed";
    }

    /// <summary>
    ///     Asksvin Harness items lying within 8 m of where the lab's Asksvin was when the harness came off (saddle
    ///     dropped / killed). Not where it is now: a18full2 - the unsaddled Asksvin walked 10 m away in 1.8 s, so the
    ///     harness at the drop spot counted 0. Returns "harness items on the ground N".
    /// </summary>
    [TestHook("GunPowdered.harnessItemsNear")]
    private static string HarnessItemsNear()
    {
        Vector3 at;
        if (_lastAnimalPos != Vector3.zero)
        {
            at = _lastAnimalPos;
        }
        else if (AsksvinTowTestHooks.Animal != null)
        {
            at = AsksvinTowTestHooks.Animal.transform.position;
        }
        else
        {
            at = Vector3.zero;
        }

        int n = 0, elsewhere = 0;
        foreach (ItemDrop d in Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None))
        {
            if (d == null || Utils.GetPrefabName(d.gameObject) != GunPowderedPrefabs.AsksvinHarness)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "TowEndTestHooks.HarnessItemsNear: skips to the next item (continue) because d == null || " +
                            "Utils.GetPrefabName(d.gameObject) != GunPowderedPrefabs.AsksvinHarness (line 54)");
                }

                continue;
            }

            if (Vector3.Distance(d.transform.position, at) < DropMetres)
            {
                n += d.m_itemData.m_stack;
            }
            else
            {
                elsewhere += d.m_itemData.m_stack;
            }
        }

        ModLog.Info("TowEndTestHooks: harness items on the ground " + n + " within 8 m of " + at.ToString("0.0") +
                    " (where the harness came off), " + elsewhere + " elsewhere");
        return "harness items on the ground " + n;
    }

    /// The arena step forgets the last drop spot, so a later test never measures from an earlier test's Asksvin.
    internal static void ForgetDropSpot()
    {
        _lastAnimalPos = Vector3.zero;
    }

    /// <summary>Sets the live tow joint's break force (N), so the next pull breaks it. Returns "break force N" or why
    /// not.</summary>
    [TestHook("GunPowdered.mobileCannonBreakForce")]
    private static string BreakForce(double newtons)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"TowEndTestHooks.BreakForce(newtons={newtons})");
        }

        GameObject cannon = MobileCannonTestHooks.Cannon;
        ConfigurableJoint j = cannon != null ? cannon.GetComponent<ConfigurableJoint>() : null;
        if (j == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("TowEndTestHooks.BreakForce: returns \"no tow joint\" because j == null (line 73)");
            }

            return "no tow joint";
        }

        j.breakForce = (float)newtons;
        if (AsksvinTowTestHooks.Animal != null)
        {
            _lastAnimalPos = AsksvinTowTestHooks.Animal.transform.position;
        }

        string breakForceResult = "break force " + newtons.ToString("0");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"TowEndTestHooks.BreakForce: returns {breakForceResult} (line 76)");
        }

        return breakForceResult;
    }
}
