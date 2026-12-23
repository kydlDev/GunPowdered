// ThrowSolids.cs - what a thrown grenade bounces on or bursts against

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
///     Looks for the first solid on a piece of the flight. Expected outcome: the share of the way (0 to 1), or null
///     when nothing is hit.
/// </summary>
internal static class ThrowSolids
{
    private static int _solidsMask;

    internal static bool IsLocalPlayer(Collider c)
    {
        bool isLocalPlayerResult = Player.m_localPlayer != null
            && c.GetComponentInParent<Player>() == Player.m_localPlayer;
        if (RuleLog.Due("ThrowSolids.IsLocalPlayer:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("ThrowSolids.IsLocalPlayer:1", RuleLog.StatusSeconds,
                $"ThrowSolids.IsLocalPlayer: returns {RuleLog.Shown(isLocalPlayerResult)}");
        }

        return isLocalPlayerResult;
    }

    /// <summary>
    ///     The layers the game's projectile hits (cached); the aim drops the chosen spot onto the same ground the
    ///     grenade lands on.
    /// </summary>
    internal static int SolidsMask()
    {
        if (RuleLog.Due("ThrowSolids.SolidsMask", RuleLog.StatusSeconds))
        {
            ModLog.Every("ThrowSolids.SolidsMask", RuleLog.StatusSeconds,
                $"ThrowSolids.SolidsMask - tick {System.Environment.TickCount}");
        }

        if (_solidsMask == 0)
        {
            _solidsMask = ReadSolidsMask();
        }

        int solidsMask = _solidsMask;
        if (RuleLog.Due("ThrowSolids.SolidsMask:176", RuleLog.StatusSeconds))
        {
            ModLog.Every("ThrowSolids.SolidsMask:176", RuleLog.StatusSeconds,
                $"ThrowSolids.SolidsMask: returns {solidsMask} (line 176)");
        }

        return solidsMask;
    }

    private static int ReadSolidsMask()
    {
        FieldInfo f = AccessTools.Field(typeof(Projectile), "s_rayMaskSolids");
        int game = f != null ? (int)f.GetValue(null) : 0;
        int mask = game != 0
            ? game
            : LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain",
                "character", "character_net",
                "character_ghost", "hitbox", "character_noenv", "vehicle");
        ModLog.Verbose("ThrowArcView: ray mask " + mask +
                       (game != 0 ? " (the game's projectile mask)" : " (fallback, the game's mask was not set yet)"));
        return mask;
    }
}
