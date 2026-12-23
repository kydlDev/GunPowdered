// CannonBallFlight.Part2.cs - more members of CannonBallFlight (class split: no class over 500 lines)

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

internal sealed partial class CannonBallFlight
{
    private void PassThrough(Collider c, Vector3 at)
    {
        _passed++;
        _passedRoots.Add(RootId(c));
        _momentum = CannonRules.MomentumAfter(_passed, ModSettings.CannonPassFactor.Value);
        float hit = Flat(_origin, at), land = CannonRules.PassThroughLanding(_target, hit);
        LastPassAt = hit;
        Vector3 spot = _origin + _flatDir * land;
        spot.y = GroundY(spot);
        float speed = Mathf.Max(0.5f, _speed * _momentum);
        LaunchSolution s = LaunchSolver.Solve(ToArc(at), ToArc(spot), speed, ModSettings.CannonGravity.Value,
            Time.fixedDeltaTime);
        _pos = at;
        _vel = ToVec(s.Direction) * speed;
        transform.position = _pos;
        ModLog.Verbose("CannonBallFlight: passed " + Name(c) + " at " + Fmt(hit) + " m, now " + Fmt(speed) +
                       " m/s, lands at " + Fmt(land)
                       + " m (aimed " + Fmt(_target) + " m), reachable " + s.Reachable);
    }

    private float HitCreature(Character creature, Vector3 at)
    {
        if (RuleLog.Due("CannonBallFlight.HitCreature", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.HitCreature", RuleLog.StatusSeconds,
                $"CannonBallFlight.HitCreature(creature={RuleLog.Shown(creature)}, at={RuleLog.Shown(at)})");
        }

        HitData hit = MakeHit(at);
        creature.Damage(hit);
        string label = "cannon ball hit " + creature.m_name;
        float total = hit.m_damage.m_pierce + hit.m_damage.m_blunt;
        FlightRecorder.Track(creature, label,
            () => "hit by a cannon ball for " + Fmt(total) + " (pierce + blunt), pass " + _passed);
        float hitCreature = total;
        if (RuleLog.Due("CannonBallFlight.HitCreature:243", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.HitCreature:243", RuleLog.StatusSeconds,
                $"CannonBallFlight.HitCreature: returns {hitCreature} (line 243)");
        }

        return hitCreature;
    }

    private float HitTree(IDestructible tree, Vector3 at)
    {
        if (RuleLog.Due("CannonBallFlight.HitTree", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.HitTree", RuleLog.StatusSeconds,
                $"CannonBallFlight.HitTree(tree={RuleLog.Shown(tree)}, at={RuleLog.Shown(at)})");
        }

        HitData hit = MakeHit(at);
        hit.m_damage.m_chop =
            hit.m_damage.m_pierce +
            hit.m_damage.m_blunt; // a tree only cares for chopping; the ball breaks it like an axe
        tree.Damage(hit);
        float hitTree = hit.m_damage.m_pierce + hit.m_damage.m_blunt;
        if (RuleLog.Due("CannonBallFlight.HitTree:252", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.HitTree:252", RuleLog.StatusSeconds,
                $"CannonBallFlight.HitTree: returns {hitTree} (line 252)");
        }

        return hitTree;
    }

    private static ImpactKind KindOf(bool passable, IDestructible solid)
    {
        if (RuleLog.Due("CannonBallFlight.KindOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.KindOf", RuleLog.StatusSeconds,
                $"CannonBallFlight.KindOf(passable={RuleLog.Shown(passable)}, solid={RuleLog.Shown(solid)})");
        }

        if (passable)
        {
            const ImpactKind kindOfResult = ImpactKind.Passable;
            if (RuleLog.Due("CannonBallFlight.KindOf:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.KindOf:1", RuleLog.StatusSeconds,
                    $"CannonBallFlight.KindOf: returns {RuleLog.Shown(kindOfResult)} because passable");
            }

            return kindOfResult;
        }

        ImpactKind kindOf = solid != null ? ImpactKind.Solid : ImpactKind.Ground;
        if (RuleLog.Due("CannonBallFlight.KindOf:259", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.KindOf:259", RuleLog.StatusSeconds,
                $"CannonBallFlight.KindOf: returns {kindOf} (line 259)");
        }

        return kindOf;
    }

    // the damage of one impact on whatever was struck (exactly one of creature / tree / solid is set)
    private float Damage(Character creature, IDestructible tree, IDestructible solid, Collider c, Vector3 at)
    {
        if (RuleLog.Due("CannonBallFlight.Damage", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Damage", RuleLog.StatusSeconds,
                $"CannonBallFlight.Damage(creature={RuleLog.Shown(creature)}, tree={RuleLog.Shown(tree)}, " +
                    $"solid={RuleLog.Shown(solid)}, c={RuleLog.Shown(c)}, at={RuleLog.Shown(at)})");
        }

        if (creature != null)
        {
            float damageResult2 = HitCreature(creature, at);
            if (RuleLog.Due("CannonBallFlight.Damage:3", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Damage:3", RuleLog.StatusSeconds,
                    $"CannonBallFlight.Damage: returns {RuleLog.Shown(damageResult2)} because creature != null");
            }

            return damageResult2;
        }

        float damageResult = tree != null ? HitTree(tree, at) : HitSolid(solid, c, at);
        if (RuleLog.Due("CannonBallFlight.Damage:267", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Damage:267", RuleLog.StatusSeconds,
                $"CannonBallFlight.Damage: returns {damageResult} (line 267)");
        }

        return damageResult;
    }

    // a building piece (WearNTear) or a rock (MineRock, MineRock5, Destructible) under the collider; null for bare
    // ground
    private static IDestructible SolidOf(Collider c)
    {
        if (RuleLog.Due("CannonBallFlight.SolidOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.SolidOf", RuleLog.StatusSeconds,
                $"CannonBallFlight.SolidOf(c={RuleLog.Shown(c)})");
        }

        IDestructible piece = c.GetComponentInParent<WearNTear>();
        IDestructible solidOfResult = piece ?? (IDestructible)c.GetComponentInParent<MineRock5>() ??
            (IDestructible)c.GetComponentInParent<MineRock>()
            ?? c.GetComponentInParent<Destructible>();
        if (RuleLog.Due("CannonBallFlight.SolidOf:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.SolidOf:5", RuleLog.StatusSeconds,
                $"CannonBallFlight.SolidOf: returns {RuleLog.Shown(solidOfResult)}");
        }

        return solidOfResult;
    }

    // D-055 addendum 1: a building or rock takes the ball's damage (the reduced share after a pass, via the momentum in
    // MakeHit) and still ends the flight. Rocks only care for pickaxe damage: both balls carry their own pickaxe number
    // (D-108: hand 150, mobile 250); the hit collider tells a MineRock(5) which part was struck.
    private float HitSolid(IDestructible solid, Collider c, Vector3 at)
    {
        HitData hit = MakeHit(at);
        hit.m_hitCollider = c;
        float total = hit.m_damage.m_pierce + hit.m_damage.m_blunt + hit.m_damage.m_pickaxe;
        bool building = solid is WearNTear;
        solid.Damage(hit);
        ModLog.Verbose("CannonBallFlight: " + (building ? "building piece " : "rock ") + Name(c) + " takes " +
                       Fmt(total) + " (momentum "
                       + Fmt(_momentum) + ")");
        float hitSolid = total;
        if (RuleLog.Due("CannonBallFlight.HitSolid:291", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.HitSolid:291", RuleLog.StatusSeconds,
                $"CannonBallFlight.HitSolid: returns {hitSolid} (line 291)");
        }

        return hitSolid;
    }
}
