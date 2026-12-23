// AsksvinTowTestHooks.Part2.cs - more members of AsksvinTowTestHooks (class split: no class over 500 lines)

using System.Linq;
using System.Text;
using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

internal static partial class AsksvinTowTestHooks
{
    /// <summary>
    ///     Sends the spawned Asksvin after the local player, who stands <paramref name="metres" /> from it on the far
    ///     side from the cannon: it walks/runs there towing the cannon. Returns "following".
    /// </summary>
    [TestHook("GunPowdered.asksvinFollow")]
    private static string Follow(double metres)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinTowTestHooks.Follow(metres={metres})");
        }

        Player p = Player.m_localPlayer;
        MonsterAI ai = Animal != null ? Animal.GetComponent<MonsterAI>() : null;
        if (p == null || ai == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "AsksvinTowTestHooks.Follow: returns \"no player or no asksvin\" because p == null || ai == null " +
                        "(line 194)");
            }

            return "no player or no asksvin";
        }

        GameObject cannon = MobileCannonTestHooks.Cannon;
        Vector3 away = cannon != null
            ? Vector3.ProjectOnPlane(Animal.transform.position - cannon.transform.position, Vector3.up).normalized
            : Animal.transform.forward;
        Vector3
            at = Animal.transform.position +
                 away * (float)metres; // straight away from the cannon, so the animal pulls it, not runs through it
        float h;
        if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(at, out h))
        {
            at.y = h;
        }

        Rigidbody body = p.GetComponent<Rigidbody>();
        p.transform.position = at;
        if (body != null)
        {
            body.position = at;
            body.linearVelocity = Vector3.zero;
        }

        if (cannon != null)
        {
            CannonStart = cannon.transform.position; // after the hitch snap: only the towing counts
        }

        ai.SetFollowTarget(p.gameObject);
        string followResult = "following, player " + metres.ToString("0") + " m ahead";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinTowTestHooks.Follow: returns {followResult} (line 209)");
        }

        return followResult;
    }

    /// <summary>
    ///     A sharp turn for the towing Asksvin: the player (its follow target) jumps <paramref name="metres" /> ahead
    ///     of it, turned <paramref name="degrees" /> from its heading (+ right), and the animal runs there. Returns
    ///     "turn D deg, player M m".
    /// </summary>
    [TestHook("GunPowdered.asksvinTurn")]
    private static string Turn(double degrees, double metres)
    {
        Player p = Player.m_localPlayer;
        MonsterAI ai = Animal != null ? Animal.GetComponent<MonsterAI>() : null;
        if (p == null || ai == null)
        {
            if (RuleLog.Due("AsksvinTowTestHooks.Turn:218", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinTowTestHooks.Turn:218", RuleLog.StatusSeconds,
                    "AsksvinTowTestHooks.Turn: returns \"no player or no asksvin\" because p == null || ai == null " +
                        "(line 218)");
            }

            return "no player or no asksvin";
        }

        Vector3 dir = Quaternion.Euler(0f, (float)degrees, 0f) *
                      Vector3.ProjectOnPlane(Animal.transform.forward, Vector3.up).normalized;
        Vector3 at = Animal.transform.position + dir * (float)metres;
        float h;
        if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(at, out h))
        {
            at.y = h;
        }

        Rigidbody body = p.GetComponent<Rigidbody>();
        p.transform.position = at;
        if (body != null)
        {
            body.position = at;
            body.linearVelocity = Vector3.zero;
        }

        ai.SetFollowTarget(p.gameObject);
        ModLog.Info("AsksvinTowTestHooks: turn " + degrees.ToString("0") + " deg, player " + metres.ToString("0") +
                    " m ahead of the asksvin");
        return "turn " + degrees.ToString("0") + " deg, player " + metres.ToString("0") + " m";
    }
}
