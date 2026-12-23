// CannonEffects.cs - The Hand Cannon's looks and sounds, all vanilla effect prefabs (names checked in game ...

using System.Collections.Generic;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     The Hand Cannon's looks and sounds, all vanilla effect prefabs (names checked in game 2026-11-18, probe run):
///     sparks and smoke at the touch hole while the fuse burns (D-052 addendum), the muzzle blast, and the spark burst
///     at every ball impact (D-054: pass-through and final; purely visual, nothing is set on fire). These vanilla
///     effects carry a network view: ONE client (the one that lit the fuse / flies the ball) makes them and every other
///     client sees them through the network, as the game does with its own hit effects.
/// </summary>
internal static class CannonEffects
{
    // sparks (the torch's own hit sparks) and a small grey puff (stone dust): vfx_FireAddFuel was a flame burst, too
    // much like fire (run cannonV)
    private static readonly string[] Fuse = { "vfx_torch_hit", "vfx_RockHit", "sfx_FireAddFuel" };
    private static readonly string[] Muzzle = { "fx_turret_fire", "vfx_arbalest_fire", "sfx_arbalest_fire" };
    private static readonly string[] Impact = { "vfx_HitSparks", "vfx_sledge_iron_hit", "sfx_sledge_iron_hit" };
    private static readonly HashSet<string> Refused = new();

    /// <summary>How many effect bursts were played since the start (test hooks read them).</summary>
    internal static int FuseCount { get; private set; }

    internal static int MuzzleCount { get; private set; }
    internal static int ImpactCount { get; private set; }

    /// <summary>
    ///     Sparks and smoke out of the touch hole. Expected outcome: the number of effect objects made (0 when none of
    ///     the prefabs exists).
    /// </summary>
    internal static int PlayFuse(Vector3 at)
    {
        if (RuleLog.Due("CannonEffects.PlayFuse", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonEffects.PlayFuse", RuleLog.StatusSeconds,
                $"CannonEffects.PlayFuse(at={RuleLog.Shown(at)})");
        }

        FuseCount++;
        int play = Play(Fuse, at, Quaternion.LookRotation(Vector3.up));
        if (RuleLog.Due("CannonEffects.PlayFuse:32", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonEffects.PlayFuse:32", RuleLog.StatusSeconds,
                $"CannonEffects.PlayFuse: returns {play} (line 32)");
        }

        return play;
    }

    /// <summary>The blast out of the muzzle, along the shot. Expected outcome: the number of effect objects
    /// made.</summary>
    internal static int PlayMuzzle(Vector3 at, Vector3 forward)
    {
        if (RuleLog.Due("CannonEffects.PlayMuzzle", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonEffects.PlayMuzzle", RuleLog.StatusSeconds,
                $"CannonEffects.PlayMuzzle(at={RuleLog.Shown(at)}, forward={RuleLog.Shown(forward)})");
        }

        MuzzleCount++;
        int playMuzzle = Play(Muzzle, at,
            Quaternion.LookRotation(forward.sqrMagnitude > 0f ? forward : Vector3.forward));
        if (RuleLog.Due("CannonEffects.PlayMuzzle:40", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonEffects.PlayMuzzle:40", RuleLog.StatusSeconds,
                $"CannonEffects.PlayMuzzle: returns {playMuzzle} (line 40)");
        }

        return playMuzzle;
    }

    /// <summary>The spark burst where the ball hits something. Expected outcome: the number of effect objects
    /// made.</summary>
    internal static int PlayImpact(Vector3 at, Vector3 normal)
    {
        if (RuleLog.Due("CannonEffects.PlayImpact", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonEffects.PlayImpact", RuleLog.StatusSeconds,
                $"CannonEffects.PlayImpact(at={RuleLog.Shown(at)}, normal={RuleLog.Shown(normal)})");
        }

        ImpactCount++;
        int playImpact = Play(Impact, at, Quaternion.LookRotation(normal.sqrMagnitude > 0f ? normal : Vector3.up));
        if (RuleLog.Due("CannonEffects.PlayImpact:48", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonEffects.PlayImpact:48", RuleLog.StatusSeconds,
                $"CannonEffects.PlayImpact: returns {playImpact} (line 48)");
        }

        return playImpact;
    }

    private static int Play(string[] names, Vector3 at, Quaternion rotation)
    {
        if (ZNetScene.instance == null)
        {
            if (RuleLog.Due("CannonEffects.Play:53", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonEffects.Play:53", RuleLog.StatusSeconds,
                    $"CannonEffects.Play: returns 0 because ZNetScene.instance == null (line 53) - " +
                        $"names={RuleLog.Shown(names)}, at={RuleLog.Shown(at)}, rotation={RuleLog.Shown(rotation)}");
            }

            return 0;
        }

        int made = 0;
        foreach (string n in names)
        {
            GameObject prefab = ZNetScene.instance.GetPrefab(n);
            if (prefab == null)
            {
                if (Refused.Add(n))
                {
                    ModLog.Warn("CannonEffects: effect " + n + " not found, left out");
                }

                if (RuleLog.Due("CannonEffects.Play:61", RuleLog.StatusSeconds))
                {
                    ModLog.Every("CannonEffects.Play:61", RuleLog.StatusSeconds,
                        $"CannonEffects.Play: skips to the next item (continue) (line 61) - " +
                            $"names={RuleLog.Shown(names)}, at={RuleLog.Shown(at)}, " +
                            $"rotation={RuleLog.Shown(rotation)}");
                }

                continue;
            }

            Object.Instantiate(prefab, at, rotation);
            made++;
        }

        int play = made;
        if (RuleLog.Due("CannonEffects.Play:66", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonEffects.Play:66", RuleLog.StatusSeconds,
                $"CannonEffects.Play: returns {play} (line 66)");
        }

        return play;
    }
}
