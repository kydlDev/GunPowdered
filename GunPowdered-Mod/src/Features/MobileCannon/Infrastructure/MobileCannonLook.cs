// MobileCannonLook.cs - D-182: which part of a Mobile Cannon the local player looks at - the handle (the ...

using GunPowdered.Features.MobileCannon.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     D-182: which part of a Mobile Cannon the local player looks at - the handle (the cart's own E: grab and push) or
///     the rest of the cannon (E loads it). Uses the same camera ray as the game's hover search
///     (Player.FindHoverObject: camera forward, 50 m), so it agrees with the hover text.
/// </summary>
internal static class MobileCannonLook
{
    private static readonly RaycastHit[] Hits = new RaycastHit[32];

    /// <summary>
    ///     Distance (m) from the point the camera ray hits on <paramref name="cart" /> to its handle; NaN when the ray
    ///     does not hit the cart.
    /// </summary>
    internal static float MetresFromHandle(Vagon cart)
    {
        if (cart == null || cart.m_attachPoint == null || GameCamera.instance == null)
        {
            if (RuleLog.Take("MobileCannonLook.MetresFromHandle:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonLook.MetresFromHandle:none", RuleLog.StatusSeconds,
                    "MobileCannonLook.MetresFromHandle: returns NaN because cart == null || cart.m_attachPoint == " +
                    "null || GameCamera.instance == null (line 19)");
            }

            return float.NaN;
        }

        Transform cam = GameCamera.instance.transform;
        int n = Physics.RaycastNonAlloc(cam.position, cam.forward, Hits, 50f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue, from = float.NaN;
        for (int i = 0; i < n; i++)
        {
            if (!IsNearerHit(Hits[i], cart, best))
            {
                if (RuleLog.Take("MobileCannonLook.MetresFromHandle:skip", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MobileCannonLook.MetresFromHandle:skip", RuleLog.StatusSeconds,
                        "MobileCannonLook.MetresFromHandle: skips to the next item (continue) because the hit is not " +
                        "on this cart or is farther (line 26)");
                }

                continue;
            }

            best = Hits[i].distance;
            from = Vector3.Distance(Hits[i].point, cart.m_attachPoint.position);
        }

        if (RuleLog.Take("MobileCannonLook.MetresFromHandle", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonLook.MetresFromHandle", RuleLog.StatusSeconds,
                $"MobileCannonLook.MetresFromHandle: {n} hit(s), looked-at point {RuleLog.Shown(from)} m from the " +
                $"handle (line 30)");
        }

        return from;
    }

    private static bool IsNearerHit(RaycastHit hit, Vagon cart, float best)
    {
        bool nearer = hit.collider != null && hit.collider.GetComponentInParent<Vagon>() == cart && hit.distance < best;
        if (RuleLog.Take("MobileCannonLook.IsNearerHit", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonLook.IsNearerHit", RuleLog.StatusSeconds,
                $"MobileCannonLook.IsNearerHit: returns {RuleLog.Shown(nearer)}");
        }

        return nearer;
    }

    /// <summary>Whether the local player looks at the handle of <paramref name="cart" />.</summary>
    internal static bool AtHandle(Vagon cart)
    {
        bool atHandleResult = CartUseRules.OnHandle(MetresFromHandle(cart));
        if (RuleLog.Take("MobileCannonLook.AtHandle:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonLook.AtHandle:1", RuleLog.StatusSeconds,
                $"MobileCannonLook.AtHandle: returns {RuleLog.Shown(atHandleResult)}");
        }

        return atHandleResult;
    }
}
