// GrenadeTestHooks.Part2.cs - more members of GrenadeTestHooks (class split: no class over 500 lines)

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using GunPowdered.Bootstrap;
using GunPowdered.Core;
using GunPowdered.Features.Grenades.Infrastructure;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

internal static partial class GrenadeTestHooks
{
    private const float NearMetres = 20f;

    /// Removes the pieces earlier tests left standing in front of the thrower (a Rain Barrel 4 m ahead stopped the
    /// drawn arc 1.8 m out in the full chain). Only pieces of this mod (prefab GP_*) within 20 m. Returns "removed N".
    [TestHook("GunPowdered.removeStationsNearby")]
    private static string RemoveStationsNearby()
    {
        Player p = Player.m_localPlayer;
        if (p == null || ZNetScene.instance == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "GrenadeTestHooks.RemoveStationsNearby: returns \"removed 0 (no player)\" because p == null || " +
                        "ZNetScene.instance == null (line 216)");
            }

            return "removed 0 (no player)";
        }

        int n = 0;
        foreach (Piece piece in Object.FindObjectsByType<Piece>(FindObjectsSortMode.None))
        {
            if (!Utils.GetPrefabName(piece.gameObject).StartsWith("GP_") ||
                Vector3.Distance(p.transform.position, piece.transform.position) > NearMetres)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "GrenadeTestHooks.RemoveStationsNearby: skips to the next item (continue) because " +
                            "!Utils.GetPrefabName(piece.gameObject).StartsWith(\"GP_\") || " +
                            "Vector3.Distance(p.transform.position, piece.transform.position) > 20f (line 220)");
                }

                continue;
            }

            ZNetView nv = piece.GetComponent<ZNetView>();
            if (nv != null && nv.IsValid())
            {
                nv.ClaimOwnership();
                ZNetScene.instance.Destroy(piece.gameObject);
            }
            else
            {
                Object.Destroy(piece.gameObject);
            }

            n++;
        }

        ModLog.Verbose("GrenadeTestHooks: removed " + n + " station piece(s) of the mod near the thrower");
        return "removed " + n;
    }

    /// <summary>
    ///     D-157: the landed-grenade fuse: "fuse F s, bursts B, landed now L" (F = the last fuse this client set up
    ///     from the thrower's Explosives level).
    /// </summary>
    [TestHook("GunPowdered.grenadeFuse")]
    private static string Fuse()
    {
        ModLog.Verbose("GrenadeTestHooks.Fuse()");
        int landed = Object.FindObjectsByType<GrenadeFuse>(FindObjectsSortMode.None).Length;
        string s = "fuse " + GrenadeFuse.LastFuse.ToString("0.00", CultureInfo.InvariantCulture) + " s, bursts " +
                   GrenadeFuse.Bursts + ", landed now " + landed;
        ModLog.Info("GrenadeTestHooks.Fuse: returns " + s);
        return s;
    }

    // the blast is the grenade's own explosion prefab: its first new instance after the throw is where the grenade
    // burst
    private static IEnumerator WatchBlast()
    {
        _running = true;
        float until = Time.time + WaitBlast;
        while (Time.time < until && !_blast.HasValue)
        {
            foreach (Aoe a in Object.FindObjectsByType<Aoe>(FindObjectsSortMode.None))
            {
                if (a.name.StartsWith(GrenadeSetup.ExplosionId) && !OldBlasts.Contains(a.GetInstanceID()))
                {
                    _blast = a.transform.position;
                    if (RuleLog.IsOn())
                    {
                        ModLog.Verbose(
                            "GrenadeTestHooks.WatchBlast: leaves the loop / case (break) because " +
                                "a.name.StartsWith(GrenadeSetup.ExplosionId) && " +
                                "!OldBlasts.Contains(a.GetInstanceID()) (line 250)");
                    }

                    break;
                }
            }

            yield return null;
        }

        _note = _blast.HasValue
            ? "burst at " + _blast.Value.ToString("0.00") + ", " + (Time.time - _thrownAt).ToString("0.00") +
              " s after the throw"
            : "no blast within " + WaitBlast + " s";
        ModLog.Verbose("GrenadeTestHooks: " + _note);
        _running = false;
    }
}
