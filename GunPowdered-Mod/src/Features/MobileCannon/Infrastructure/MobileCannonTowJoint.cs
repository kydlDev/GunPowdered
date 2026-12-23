// MobileCannonTowJoint.cs - The values of the joint between a Mobile Cannon and its Asksvin

using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     Sets the joint between a Mobile Cannon and its Asksvin, and measures how fast a body moves over the ground.
/// </summary>
internal static class MobileCannonTowJoint
{
    private const float DefaultBreakForce = 40000f;
    private const float ForceShare = 4f;
    private const float JointSlack = 0.001f;
    private const float DefaultSpring = 5000f;
    private const float DefaultDamping = 1000f;
    private const float DampingShare = 2f;

    internal static float FlatSpeed(Rigidbody body)
    {
        float speed = body != null ? Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude : 0f;
        if (RuleLog.Due("MobileCannonTowJoint.FlatSpeed", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowJoint.FlatSpeed", RuleLog.StatusSeconds,
                $"MobileCannonTowJoint.FlatSpeed: returns {speed:0.0} m/s");
        }

        return speed;
    }

    /// <summary>The play and the spring of the joint, taken from the cart's own.</summary>
    internal static void Loosen(ConfigurableJoint joint, Vagon vagon)
    {
        joint.breakForce = vagon != null ? vagon.m_breakForce * ForceShare : DefaultBreakForce;
        // x and y stay Limited with the cart's soft spring (Locked was tried in a9fix1: the snap's 0.15 m correction
        // kicked the cannon over at the hitch). The few cm of sag are hidden: the harness model's hook ring and chain
        // end ride the cannon's tow ring (AsksvinHarness skin, third bone).
        joint.xMotion = ConfigurableJointMotion.Limited;
        joint.yMotion = ConfigurableJointMotion.Limited;
        joint.zMotion = ConfigurableJointMotion.Locked;
        joint.linearLimit = new SoftJointLimit { limit = JointSlack };
        // 4x the cart's spring: with the cart's own the ring stretched up to 1 m off the hook in 90 degree turns at
        // full speed (a9fix2 log)
        joint.linearLimitSpring = new SoftJointLimitSpring
        {
            spring = (vagon != null ? vagon.m_spring : DefaultSpring) * ForceShare,
            damper = (vagon != null ? vagon.m_springDamping : DefaultDamping) * DampingShare
        };
        ModLog.Verbose($"MobileCannonTowJoint.Loosen: break force {joint.breakForce}, from the cart {vagon != null}");
    }
}
