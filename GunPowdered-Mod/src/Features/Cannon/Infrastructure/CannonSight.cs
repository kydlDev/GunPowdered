// CannonSight.cs - where the player looks and how far away that is on the ground

using System.Collections.Generic;
using System.Globalization;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Grenades.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     What the crosshair of a gunner points at. Expected outcome: a point the camera ray hits (never the gun or the
///     gunner), or the point at the ray's end.
/// </summary>
internal static class CannonSight
{
    private const float RayStartHeight = 60f;
    private const float GroundRayLength = 200f;
    private const float RayLength = 200f;
    private static readonly RaycastHit[] Hits = new RaycastHit[24];

    internal static Vector3 LookPoint(CannonMount mount, Player p)
    {
        Transform cam = GameCamera.instance != null ? GameCamera.instance.transform : p.transform;
        int n = Physics.RaycastNonAlloc(cam.position, cam.forward, Hits, RayLength, CannonBallFlight.Mask(),
            QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        Vector3 point = cam.position + cam.forward * RayLength;
        for (int i = 0; i < n; i++)
        {
            if (Hits[i].distance < best && IsTarget(Hits[i].collider, mount, p))
            {
                best = Hits[i].distance;
                point = Hits[i].point;
            }
        }

        if (RuleLog.Due("CannonSight.LookPoint", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonSight.LookPoint", RuleLog.StatusSeconds,
                $"CannonSight.LookPoint: {n} hits, returns {point:0.0}");
        }

        return point;
    }

    // not the player, not the cannon
    private static bool IsTarget(Collider hit, CannonMount mount, Player p)
    {
        Transform t = hit != null ? hit.transform : null;
        bool target = t != null && !t.IsChildOf(p.transform) && !t.IsChildOf(mount.transform);
        if (RuleLog.Due("CannonSight.IsTarget", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonSight.IsTarget", RuleLog.StatusSeconds, $"CannonSight.IsTarget: returns {target}");
        }

        return target;
    }

    internal static float GroundY(Vector3 spot)
    {
        if (RuleLog.Due("CannonSight.GroundY", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonSight.GroundY", RuleLog.StatusSeconds,
                $"CannonSight.GroundY(spot={RuleLog.Shown(spot)})");
        }

        RaycastHit h;
        int ground = LayerMask.GetMask("Default", "static_solid", "terrain", "piece");
        if (Physics.Raycast(spot + Vector3.up * RayStartHeight, Vector3.down, out h, GroundRayLength, ground,
            QueryTriggerInteraction.Ignore))
        {
            float groundY = h.point.y;
            if (RuleLog.Due("CannonSight.GroundY:182", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonSight.GroundY:182", RuleLog.StatusSeconds,
                    $"CannonSight.GroundY: returns {groundY} because Physics.Raycast(spot + (Vector3.up * 60f), " +
                        $"Vector3.down, out h, 200f, ground, QueryTriggerInteraction.Ignore) (line 182)");
            }

            return groundY;
        }

        float groundYResult = ZoneSystem.instance != null ? ZoneSystem.instance.GetGroundHeight(spot) : spot.y;
        if (RuleLog.Due("CannonSight.GroundY:183", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonSight.GroundY:183", RuleLog.StatusSeconds,
                $"CannonSight.GroundY: returns {groundYResult} (line 183)");
        }

        return groundYResult;
    }

    internal static Vector3 Flatten(Vector3 v)
    {
        if (RuleLog.Due("CannonSight.Flatten", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonSight.Flatten", RuleLog.StatusSeconds, $"CannonSight.Flatten(v={RuleLog.Shown(v)})");
        }

        v.y = 0f;
        Vector3 flatten = v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        if (RuleLog.Due("CannonSight.Flatten:190", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonSight.Flatten:190", RuleLog.StatusSeconds,
                $"CannonSight.Flatten: returns {flatten} (line 190)");
        }

        return flatten;
    }

    internal static float Flat(Vector3 a, Vector3 b)
    {
        float flatResult = new Vector2(b.x - a.x, b.z - a.z).magnitude;
        if (RuleLog.Due("CannonSight.Flat:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonSight.Flat:5", RuleLog.StatusSeconds,
                $"CannonSight.Flat: returns {RuleLog.Shown(flatResult)}");
        }

        return flatResult;
    }
}
