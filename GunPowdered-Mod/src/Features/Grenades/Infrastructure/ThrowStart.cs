// ThrowStart.cs - Where a thrown grenade starts and which way it flies, as the game's Attack computes it

using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Grenades.Domain;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.Rendering;

namespace GunPowdered.Features.Grenades.Infrastructure;

/// <summary>
///     The start point and the direction of a throw, computed like the game does it, for the drawn arc.
/// </summary>
internal static class ThrowStart
{
    private const float SmallestSquare = 1e-6f;

    /// <summary>
    ///     The spawn point and aim of the throw as Attack.GetProjectileSpawnPoint computes them (1.0.21). The player
    ///     turns to the look direction when the attack starts, so forward is the flat look direction rather than the
    ///     body's current facing.
    /// </summary>
    internal static void SpawnAndAim(Player player, Attack attack, out Vector3 spawn, out Vector3 aim)
    {
        if (RuleLog.Due("ThrowStart.SpawnAndAim", RuleLog.StatusSeconds))
        {
            ModLog.Every("ThrowStart.SpawnAndAim", RuleLog.StatusSeconds,
                $"ThrowStart.SpawnAndAim(player={RuleLog.Shown(player)}, attack={RuleLog.Shown(attack)})");
        }

        aim = player.GetLookDir();
        Transform origin = string.IsNullOrEmpty(attack.m_attackOriginJoint)
            ? player.transform
            : Utils.FindChild(player.GetVisual().transform, attack.m_attackOriginJoint);
        if (origin == null)
        {
            origin = player.transform;
        }

        var forward = new Vector3(aim.x, 0f, aim.z);
        forward = forward.sqrMagnitude > SmallestSquare ? forward.normalized : player.transform.forward;
        var right = Vector3.Cross(Vector3.up, forward);
        spawn = origin.position + Vector3.up * attack.m_attackHeight + forward * attack.m_attackRange +
                right * attack.m_attackOffset;
        Vector3 chosen;
        if (GrenadeAim.AimFor(spawn, attack.m_launchAngle, out chosen))
        {
            aim = chosen; // D-050: aiming (or just thrown) = the direction onto the chosen spot
        }

        if (attack.m_launchAngle != 0f)
        {
            aim = Quaternion.AngleAxis(attack.m_launchAngle, Vector3.Cross(Vector3.up, aim)) * aim;
        }
    }
}
