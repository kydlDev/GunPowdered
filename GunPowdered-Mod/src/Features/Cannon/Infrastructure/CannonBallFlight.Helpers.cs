// CannonBallFlight.Helpers.cs - CannonBallFlight, part 2 (G04 class size): arming, damage, hit data, sparks, stopping
// ...

using System.Collections.Generic;
using System.Globalization;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Grenades.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>CannonBallFlight, part 2 (G04 class size): arming, damage, hit data, sparks, stopping and the small
/// helpers.</summary>
internal sealed partial class CannonBallFlight
{
    private const float PushForce = 30f;
    private const float DropHeight = 0.05f;
    private const float RayStartHeight = 60f;
    private const float RayLength = 200f;

    /// <summary>
    ///     What fired this ball (D-145): the cannon's part of the damage (the Mobile Cannon's heavier one, D-107, or
    ///     the Hand Cannon's) and the ball whose part adds to it; the same ball lies where the flight stops. Call
    ///     before <see cref="Launch" />.
    /// </summary>
    internal void Arm(bool mobileCannon, string ball)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"CannonBallFlight.Arm(mobileCannon={RuleLog.Shown(mobileCannon)}, ball={RuleLog.Shown(ball)})");
        }

        _mobile = mobileCannon;
        _ball = CannonAmmoRules.LoadedOrOld(ball);
        LastBall = _ball;
        LastShotDamage = Damage().ToString();
        ModLog.Verbose("CannonBallFlight: armed by the " + (_mobile ? "Mobile Cannon" : "Hand Cannon") + " with " +
                       _ball + ": " + LastShotDamage);
    }

    // D-145: the shot = the cannon's part + the ball's part
    private ShotDamage Damage()
    {
        if (RuleLog.Take("CannonBallFlight.Damage", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Damage", RuleLog.StatusSeconds,
                $"CannonBallFlight.Damage - tick {System.Environment.TickCount}");
        }

        ShotDamage cannon = _mobile
            ? new ShotDamage(0f, ModSettings.MobileCannonBlunt.Value * _blunt, ModSettings.MobileCannonPickaxe.Value,
                ModSettings.MobileCannonFire.Value, 0)
            : new ShotDamage(0f, ModSettings.CannonBlunt.Value * _blunt, ModSettings.CannonPickaxe.Value,
                ModSettings.CannonFire.Value, 0);
        var sum = ShotDamage.Sum(cannon, BallDamage(_ball));
        if (RuleLog.Take("CannonBallFlight.Damage:40", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Damage:40", RuleLog.StatusSeconds,
                $"CannonBallFlight.Damage: returns {sum} (line 40)");
        }

        return sum;
    }

    /// <summary>A ball's part of the shot (D-145), from its Tunables.</summary>
    internal static ShotDamage BallDamage(string ball)
    {
        if (RuleLog.Take("CannonBallFlight.BallDamage", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.BallDamage", RuleLog.StatusSeconds,
                $"CannonBallFlight.BallDamage(ball={RuleLog.Shown(ball)})");
        }

        if (ball == GunPowderedPrefabs.FlametalCannonBall)
        {
            ShotDamage ballDamageResult = new ShotDamage(ModSettings.FlametalBallPierce.Value, 0f, 0f, 0f,
                Mathf.RoundToInt(ModSettings.FlametalBallToolTier.Value));
            if (RuleLog.Take("CannonBallFlight.BallDamage:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.BallDamage:1", RuleLog.StatusSeconds,
                    $"CannonBallFlight.BallDamage: returns {RuleLog.Shown(ballDamageResult)} because ball == " +
                        $"GunPowderedPrefabs.FlametalCannonBall");
            }

            return ballDamageResult;
        }

        var ballDamage = new ShotDamage(ModSettings.IronBallPierce.Value, 0f, 0f, 0f,
            Mathf.RoundToInt(ModSettings.IronBallToolTier.Value));
        if (RuleLog.Take("CannonBallFlight.BallDamage:48", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.BallDamage:48", RuleLog.StatusSeconds,
                $"CannonBallFlight.BallDamage: returns {ballDamage} (line 48)");
        }

        return ballDamage;
    }

    private HitData MakeHit(Vector3 at)
    {
        if (RuleLog.Take("CannonBallFlight.MakeHit", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.MakeHit", RuleLog.StatusSeconds,
                $"CannonBallFlight.MakeHit(at={RuleLog.Shown(at)})");
        }

        var hit = new HitData();
        ShotDamage d = Damage().Times(_momentum);
        hit.m_damage.m_pierce = d.Pierce;
        hit.m_damage.m_blunt = d.Blunt;
        hit.m_damage.m_pickaxe = d.Pickaxe;
        hit.m_damage.m_fire = BurnRules.Total(d.FirePerSecond);
        hit.m_point = at;
        hit.m_dir = _vel.sqrMagnitude > 0f ? _vel.normalized : _flatDir;
        hit.m_pushForce = PushForce * _momentum;
        hit.m_toolTier = (short)d.ToolTier;
        if (_shooter != null)
        {
            hit.SetAttacker(_shooter);
        }

        HitData makeHit = hit;
        if (RuleLog.Take("CannonBallFlight.MakeHit:65", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.MakeHit:65", RuleLog.StatusSeconds,
                $"CannonBallFlight.MakeHit: returns {makeHit} (line 65)");
        }

        return makeHit;
    }

    private void Spark(Vector3 at, Vector3 normal)
    {
        if (RuleLog.Take("CannonBallFlight.Spark", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Spark", RuleLog.StatusSeconds,
                $"CannonBallFlight.Spark(at={RuleLog.Shown(at)}, normal={RuleLog.Shown(normal)})");
        }

        CannonEffects.PlayImpact(at, normal);
    }

    // the flight ends: a Cannon Ball item lies there to be picked up and used again (D-053), the flying ball goes away
    // a moment later
    private void Stop(Vector3 at, string why)
    {
        if (!_flying)
        {
            if (RuleLog.Take("CannonBallFlight.Stop:77", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Stop:77", RuleLog.StatusSeconds,
                    $"CannonBallFlight.Stop: returns because !_flying (line 77) - at={RuleLog.Shown(at)}, " +
                        $"why={RuleLog.Shown(why)}, _flying={RuleLog.Shown(_flying)}");
            }

            return;
        }

        _flying = false;
        InFlight = false;
        CannonInventory.Drop(_ball, 1, at + Vector3.up * DropHeight);
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            r.enabled = false;
        }

        LastStop = at;
        LastDistance = Flat(_origin, at);
        LastPassed = _passed;
        LastHitCount = _hits.Count;
        LastReport = "landed at " + Fmt(LastDistance) + " m (aimed " + Fmt(_target) + " m), passed " + _passed + ", " +
                     why + ", hits: "
                     + (_hits.Count == 0 ? "none" : string.Join(", ", _hits.ToArray()));
        ModLog.Info("CannonBallFlight: " + LastReport);
        Invoke(nameof(Remove), RemoveDelay);
    }

    private void Remove()
    {
        if (RuleLog.Take("CannonBallFlight.Remove", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Remove", RuleLog.StatusSeconds,
                $"CannonBallFlight.Remove - tick {System.Environment.TickCount}");
        }

        if (_nview != null && _nview.IsValid() && _nview.IsOwner())
        {
            ZNetScene.instance.Destroy(gameObject);
        }
    }

    private static float GroundY(Vector3 spot)
    {
        if (RuleLog.Take("CannonBallFlight.GroundY", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.GroundY", RuleLog.StatusSeconds,
                $"CannonBallFlight.GroundY(spot={RuleLog.Shown(spot)})");
        }

        RaycastHit h;
        int ground = LayerMask.GetMask("Default", "static_solid", "terrain", "piece");
        if (Physics.Raycast(spot + Vector3.up * RayStartHeight, Vector3.down, out h, RayLength, ground,
            QueryTriggerInteraction.Ignore))
        {
            float groundY = h.point.y;
            if (RuleLog.Take("CannonBallFlight.GroundY:103", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.GroundY:103", RuleLog.StatusSeconds,
                    $"CannonBallFlight.GroundY: returns {groundY} because Physics.Raycast(spot + (Vector3.up * 60f), " +
                        $"Vector3.down, out h, 200f, ground, QueryTriggerInteraction.Ignore) (line 103)");
            }

            return groundY;
        }

        float groundYResult = ZoneSystem.instance != null ? ZoneSystem.instance.GetGroundHeight(spot) : spot.y;
        if (RuleLog.Take("CannonBallFlight.GroundY:104", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.GroundY:104", RuleLog.StatusSeconds,
                $"CannonBallFlight.GroundY: returns {groundYResult} (line 104)");
        }

        return groundYResult;
    }

    internal static int Mask()
    {
        if (RuleLog.Take("CannonBallFlight.Mask", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Mask", RuleLog.StatusSeconds,
                $"CannonBallFlight.Mask - tick {System.Environment.TickCount}");
        }

        if (_mask == 0)
        {
            _mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain",
                "vehicle", "character",
                "character_net", "character_ghost", "character_noenv", "hitbox");
        }

        int mask = _mask;
        if (RuleLog.Take("CannonBallFlight.Mask:113", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Mask:113", RuleLog.StatusSeconds,
                $"CannonBallFlight.Mask: returns {mask} (line 113)");
        }

        return mask;
    }

    private static int RootId(Collider c)
    {
        if (RuleLog.Take("CannonBallFlight.RootId", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.RootId", RuleLog.StatusSeconds,
                $"CannonBallFlight.RootId(c={RuleLog.Shown(c)})");
        }

        Component owner = (Component)c.GetComponentInParent<Character>() ??
                          (Component)c.GetComponentInParent<TreeBase>()
                          ?? (Component)c.GetComponentInParent<TreeLog>() ?? c.transform.root;
        int instanceID = owner.gameObject.GetInstanceID();
        if (RuleLog.Take("CannonBallFlight.RootId:121", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.RootId:121", RuleLog.StatusSeconds,
                $"CannonBallFlight.RootId: returns {instanceID} (line 121)");
        }

        return instanceID;
    }

    private static string Name(Collider c)
    {
        if (RuleLog.Take("CannonBallFlight.Name", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Name", RuleLog.StatusSeconds,
                $"CannonBallFlight.Name(c={RuleLog.Shown(c)})");
        }

        Character ch = c.GetComponentInParent<Character>();
        GameObject go;
        if (ch != null)
        {
            go = ch.gameObject;
        }
        else if (c.attachedRigidbody != null)
        {
            go = c.attachedRigidbody.gameObject;
        }
        else
        {
            go = c.transform.root.gameObject;
        }

        string nameResult = Utils.GetPrefabName(go.name);
        if (RuleLog.Take("CannonBallFlight.Name:129", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Name:129", RuleLog.StatusSeconds,
                $"CannonBallFlight.Name: returns {nameResult} (line 129)");
        }

        return nameResult;
    }

    private static float Flat(Vector3 a, Vector3 b)
    {
        float flatResult = new Vector2(b.x - a.x, b.z - a.z).magnitude;
        if (RuleLog.Take("CannonBallFlight.Flat:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Flat:3", RuleLog.StatusSeconds,
                $"CannonBallFlight.Flat: returns {RuleLog.Shown(flatResult)}");
        }

        return flatResult;
    }

    private static ArcVector ToArc(Vector3 v)
    {
        ArcVector toArcResult = new ArcVector(v.x, v.y, v.z);
        if (RuleLog.Take("CannonBallFlight.ToArc:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.ToArc:5", RuleLog.StatusSeconds,
                $"CannonBallFlight.ToArc: returns {RuleLog.Shown(toArcResult)}");
        }

        return toArcResult;
    }

    private static Vector3 ToVec(ArcVector v)
    {
        Vector3 toVecResult = new Vector3(v.X, v.Y, v.Z);
        if (RuleLog.Take("CannonBallFlight.ToVec:7", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.ToVec:7", RuleLog.StatusSeconds,
                $"CannonBallFlight.ToVec: returns {RuleLog.Shown(toVecResult)}");
        }

        return toVecResult;
    }

    private static string Fmt(float f)
    {
        string fmtResult = f.ToString("0.0", CultureInfo.InvariantCulture);
        if (RuleLog.Take("CannonBallFlight.Fmt:9", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Fmt:9", RuleLog.StatusSeconds,
                $"CannonBallFlight.Fmt: returns {RuleLog.Shown(fmtResult)}");
        }

        return fmtResult;
    }

    private sealed class HitOrder : IComparer<RaycastHit>
    {
        internal static readonly HitOrder Instance = new();

        public int Compare(RaycastHit a, RaycastHit b)
        {
            int compareResult = a.distance.CompareTo(b.distance);
            if (RuleLog.Take("HitOrder.Compare:11", RuleLog.StatusSeconds))
            {
                ModLog.Every("HitOrder.Compare:11", RuleLog.StatusSeconds,
                    $"HitOrder.Compare: returns {RuleLog.Shown(compareResult)}");
            }

            return compareResult;
        }
    }
}
