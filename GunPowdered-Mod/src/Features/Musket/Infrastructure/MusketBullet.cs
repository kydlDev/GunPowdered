// MusketBullet.cs - the musket's bullet and the shove of the recoil

using GunPowdered;
using System;
using System.Collections.Generic;
using System.Globalization;
using GunPowdered.Core;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace GunPowdered.Features.Musket.Infrastructure;

/// <summary>
///     Makes the bullet of one shot. Expected outcome: a flying bullet with the musket's damage; the shooter is pushed
///     back.
/// </summary>
internal static class MusketBullet
{
    internal static GameObject MakeBullet(Player player, ItemDrop.ItemData musket, Vector3 muzzle, Vector3 dir)
    {
        GameObject bullet = Object.Instantiate(MusketSetup.Bullet, muzzle, Quaternion.LookRotation(dir));
        Projectile flight = bullet.GetComponent<Projectile>();
        var hit = new HitData();
        hit.m_damage.m_pierce = MusketRules.BulletPierce;
        hit.m_damage.m_fire = BurnRules.Total(MusketRules.BulletFirePerSecond);
        hit.m_pushForce = musket.m_shared.m_attackForce;
        hit.m_skill = GunSkills.Muskets; // D-157: a hit trains Muskets (the game raises it on a creature hit)
        hit.m_blockable = true;
        hit.m_dodgeable = true;
        if (flight != null)
        {
            flight.Setup(player, dir * MusketRules.BulletSpeed, -1f, hit, musket, null);
        }

        bullet.AddComponent<MusketGun.MusketBulletTrace>().From = muzzle;
        ModLog.Verbose($"MusketBullet.MakeBullet: from {muzzle:0.00} along {dir:0.00}, flight {flight != null}");
        return bullet;
    }

    // the recoil shoves the shooter back along the flat shot direction (D-087 "recoil pushback"), through the game's
    // own pushback
    internal static float Shove(Player player, Vector3 dir)
    {
        if (RuleLog.Due("MusketBulletTrace.Shove", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.Shove", RuleLog.StatusSeconds,
                $"MusketBulletTrace.Shove(player={RuleLog.Shown(player)}, dir={RuleLog.Shown(dir)})");
        }

        Rigidbody body = player.GetComponent<Rigidbody>();
        float push = MusketRules.RecoilPushForce(MusketRules.RecoilShoveMetres, body != null ? body.mass : 0f,
            player.GetEquipmentMovementModifier());
        if (push > 0f)
        {
            player.ApplyPushback(-dir, push);
        }

        float shoveResult = push;
        if (RuleLog.Due("MusketBulletTrace.Shove:169", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.Shove:169", RuleLog.StatusSeconds,
                $"MusketBulletTrace.Shove: returns {shoveResult} (line 169)");
        }

        return shoveResult;
    }
}
