// MobileCannonDodge.cs - User 2026-11-24: a towed Mobile Cannon slides past trees and rocks the Asksvin walked ...

using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     User 2026-11-24: a towed Mobile Cannon slides past trees and rocks the Asksvin walked by, instead of catching on
///     them (a19full mobilecannon-tow-trees: a wheel caught, the joint stretched and flung the cart over). Every
///     physics step while towed, the static colliders near the cart each give a sideways push
///     (<see cref="AsksvinTowRules.SidePush" />); creatures, the Asksvin, items and the cart itself have a Rigidbody
///     and are skipped.
/// </summary>
internal static class MobileCannonDodge
{
    private const double FullLogSeconds = 5d;
    private const float SmallestSide = 0.001f;
    private const double PushLogSeconds = 0.5d;

    private static readonly Collider[] Near = new Collider[32];
    private static int _mask;
    private static float _lastPush;

    /// <summary>
    ///     Pushes <paramref name="body" /> sideways away from the obstacles near it. Returns the push (m/s^2, + =
    ///     right; 0 when nothing is near).
    /// </summary>
    internal static float Apply(Rigidbody body, Transform cart)
    {
        Vector3 fwd = Vector3.ProjectOnPlane(cart.forward, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        Vector3 middle = body.worldCenterOfMass;
        int n = Look(middle + fwd * 1.5f);
        float push = 0f;
        float strongest = 0f;
        string by = "nothing";
        for (int i = 0; i < n; i++)
        {
            Collider c = Near[i];
            float one = IsObstacle(c, cart) ? PushOf(c, middle, fwd, right) : 0f;
            push += one;
            if (Mathf.Abs(one) > Mathf.Abs(strongest))
            {
                by = c.name;
                strongest = one;
            }
        }

        _lastPush = push;

        // several colliders (one tree, two LODs) added up to 54 m/s2
        push = Mathf.Clamp(push, -AsksvinTowRules.DodgeStrength, AsksvinTowRules.DodgeStrength);
        if (push != 0f)
        {
            body.AddForce(right * push, ForceMode.Acceleration);
        }

        if (RuleLog.Due("MobileCannonDodge.Apply", PushLogSeconds))
        {
            ModLog.Every("MobileCannonDodge.Apply", PushLogSeconds,
                $"MobileCannonDodge.Apply: returns {push:0.0} m/s2 (to the right), strongest {by} {strongest:0.0}, " +
                $"colliders {n}");
        }

        return push;
    }

    private static int Look(Vector3 at)
    {
        if (_mask == 0)
        {
            _mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
        }

        int n = Physics.OverlapSphereNonAlloc(at, AsksvinTowRules.DodgeAhead, Near, _mask,
            QueryTriggerInteraction.Ignore);
        if (n == Near.Length && ModLog.IsDue("MobileCannonDodge.full", FullLogSeconds))
        {
            ModLog.Warn("MobileCannonDodge: " + n +
                        " colliders near the cart fill the buffer - some obstacles are not seen");
        }

        if (RuleLog.Due("MobileCannonDodge.Look", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonDodge.Look", RuleLog.StatusSeconds,
                $"MobileCannonDodge.Look: at {at:0.0}, returns {n}");
        }

        return n;
    }

    /// <summary>Something that stands still and is no part of the cart.</summary>
    private static bool IsObstacle(Collider c, Transform cart)
    {
        bool obstacle = c != null && c.attachedRigidbody == null && !c.transform.IsChildOf(cart);
        if (RuleLog.Due("MobileCannonDodge.IsObstacle", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonDodge.IsObstacle", RuleLog.StatusSeconds,
                $"MobileCannonDodge.IsObstacle: {(c != null ? c.name : "a destroyed collider")}, returns {obstacle}");
        }

        return obstacle;
    }

    /// <summary>
    ///     ClosestPoint fails on non-convex meshes. Their bounds' closest point was no answer either: a tree's mesh
    ///     ("Lod0") bounds hold the whole crown, so the cart was always "inside" and the push lost its side (a19play4
    ///     tow-trees: side 0.00, moved 3.6 m). The trunk stands at the bounds' centre, so a non-convex mesh counts at
    ///     its centre, at the cart's height. When the middle point sits inside a tree's box, the push keeps going the
    ///     way it was pushing (a19cannon-rep01: it flipped sides).
    /// </summary>
    private static float PushOf(Collider c, Vector3 middle, Vector3 fwd, Vector3 right)
    {
        Vector3 at = c is MeshCollider { convex: false }
            ? new Vector3(c.bounds.center.x, middle.y, c.bounds.center.z)
            : c.ClosestPoint(middle);
        Vector3 d = at - middle;
        float side = Vector3.Dot(d, right);
        if (Mathf.Abs(side) < SmallestSide && _lastPush != 0f)
        {
            side = _lastPush < 0f ? SmallestSide : -SmallestSide;
        }

        float push = AsksvinTowRules.SidePush(side, Vector3.Dot(d, fwd));
        if (RuleLog.Due("MobileCannonDodge.PushOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonDodge.PushOf", RuleLog.StatusSeconds,
                $"MobileCannonDodge.PushOf: {c.name}, side {side:0.00} m, returns {push:0.0} m/s2");
        }

        return push;
    }
}
