// CannonBallTargets.cs - Which creatures a cannon ball hits

using System;
using System.Collections.Generic;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Grenades.Domain;
using GunPowdered.Features.Skilling.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     Decides like the game does it whether a cannon ball hits a creature or flies through a friend.
/// </summary>
internal static class CannonBallTargets
{
    // the game's own friendly-fire rule for a player's projectile (Projectile.OnHit + Character.RPC_Damage, 1.0.21),
    // decided by CannonRules
    internal static bool HitsCreature(Character shooter, Character ch)
    {
        bool pvp = shooter != null && shooter.IsPVPEnabled();
        var check = new HitCheck(IsEnemy(shooter, ch), pvp, ch.IsPlayer(), ch.IsPVPEnabled());
        bool hits = CannonRules.HitsCreature(check);
        ModLog.Decision("cannon ball target", hits ? "hit" : "flies through",
            $"{Utils.GetPrefabName(ch.gameObject.name)} ({check}, tamed {ch.IsTamed()})");
        return hits;
    }

    private static bool IsEnemy(Character shooter, Character ch)
    {
        BaseAI ai = ch.GetBaseAI();
        bool provoked = ai != null && ai.IsAggravatable();
        bool wild = !ch.IsPlayer() && !ch.IsTamed();
        bool enemy = shooter != null
            ? BaseAI.IsEnemy(shooter, ch) || (provoked && shooter.IsPlayer())
            : wild;
        ModLog.Verbose($"CannonBallTargets.IsEnemy: {ch.name}, can be provoked {provoked}, returns {enemy}");
        return enemy;
    }
}
