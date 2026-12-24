// MobileCannonHands.cs - Puts a character's hands on the Mobile Cannon's push handle (D-107) after the game's ...

using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     Puts a character's hands on the Mobile Cannon's push handle (D-107) after the game's animation: each arm is bent
///     (two-bone IK) so the palm lies on its grip, palm down, fingers over the bar towards the cannon.
/// </summary>
internal static class MobileCannonHands
{
    private const int IkPasses = 3;
    private const float SmallestSquare = 1e-6f;
    private const float ShortestBone = 1e-4f;
    private const float SmallestNormalSquare = 1e-8f;

    /// <summary>
    ///     Bends both arms onto the grips. Expected outcome: true when both hands were placed (false without a humanoid
    ///     animator or grips).
    /// </summary>
    internal static bool Hold(Animator animator, Transform gripA, Transform gripB, Vector3 towardsCannon)
    {
        if (RuleLog.Take("MobileCannonHands.Hold", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonHands.Hold", RuleLog.StatusSeconds,
                $"MobileCannonHands.Hold(animator={RuleLog.Shown(animator)}, gripA={RuleLog.Shown(gripA)}, " +
                $"gripB={RuleLog.Shown(gripB)}, towardsCannon={RuleLog.Shown(towardsCannon)})");
        }

        if (!CanHold(animator, gripA, gripB))
        {
            if (RuleLog.Take("MobileCannonHands.Hold:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonHands.Hold:1", RuleLog.StatusSeconds,
                    $"MobileCannonHands.Hold: returns false because animator == null || !animator.isHuman || gripA " +
                    $"== null || gripB == null - animator={RuleLog.Shown(animator)}, gripA={RuleLog.Shown(gripA)}, " +
                    $"gripB={RuleLog.Shown(gripB)}, towardsCannon={RuleLog.Shown(towardsCannon)}");
            }

            return false;
        }

        Transform body = animator.transform;
        Vector3 right = body.right;
        // the grip on the character's right side goes to the right hand
        bool aIsRight = Vector3.Dot(gripA.position - body.position, right) >
                        Vector3.Dot(gripB.position - body.position, right);
        bool r = Arm(animator, true, aIsRight ? gripA.position : gripB.position, towardsCannon, body);
        bool l = Arm(animator, false, aIsRight ? gripB.position : gripA.position, towardsCannon, body);
        bool hold = r && l;
        if (RuleLog.Take("MobileCannonHands.Hold:24", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonHands.Hold:24", RuleLog.StatusSeconds,
                $"MobileCannonHands.Hold: returns {hold} (line 24)");
        }

        return hold;
    }

    private static bool CanHold(Animator animator, Transform gripA, Transform gripB)
    {
        bool canHold = animator != null && animator.isHuman && gripA != null && gripB != null;
        if (RuleLog.Take("MobileCannonHands.CanHold", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonHands.CanHold", RuleLog.StatusSeconds,
                $"MobileCannonHands.CanHold: returns {RuleLog.Shown(canHold)}");
        }

        return canHold;
    }

    private static bool Arm(Animator a, bool right, Vector3 grip, Vector3 forward, Transform body)
    {
        if (RuleLog.Take("MobileCannonHands.Arm", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonHands.Arm", RuleLog.StatusSeconds,
                $"MobileCannonHands.Arm(a={RuleLog.Shown(a)}, right={RuleLog.Shown(right)}, " +
                $"grip={RuleLog.Shown(grip)}, forward={RuleLog.Shown(forward)}, body={RuleLog.Shown(body)})");
        }

        Transform[] bones = ArmBones(a, right);
        Transform upper = bones[0], lower = bones[1], hand = bones[2], mid = bones[3], thumb = bones[4];
        if (bones.Any(bone => bone == null))
        {
            if (RuleLog.Take("MobileCannonHands.Arm:35", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonHands.Arm:35", RuleLog.StatusSeconds,
                    "MobileCannonHands.Arm: returns false because upper == null || lower == null || hand == null || " +
                    "mid == null || thumb == null (line 35)");
            }

            return false;
        }

        Vector3 fingers = (forward - body.up * 0.6f).normalized; // over the bar and down
        Vector3 palm = -body.up; // palm on the bar
        Vector3 elbowHint = upper.position - body.up * 0.5f + (right ? body.right : -body.right) * 0.3f;
        for (int it = 0; it < IkPasses; it++)
        {
            Orient(hand, mid, thumb, right ? 1f : -1f, fingers, palm);
            Vector3 palmOffset = (mid.position - hand.position) * 0.5f;
            Vector3 wrist = grip - palmOffset + body.up * 0.03f;
            Quaternion keep = hand.rotation;
            Solve(upper, lower, hand, wrist, elbowHint);
            hand.rotation = keep;
        }

        if (RuleLog.Take("MobileCannonHands.Arm:48", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonHands.Arm:48", RuleLog.StatusSeconds,
                $"MobileCannonHands.Arm: returns true (line 48) - a={RuleLog.Shown(a)}, " +
                $"right={RuleLog.Shown(right)}, grip={RuleLog.Shown(grip)}, forward={RuleLog.Shown(forward)}, " +
                $"body={RuleLog.Shown(body)}");
        }

        return true;
    }

    private static Transform[] ArmBones(Animator a, bool right)
    {
        Transform[] bones = right
            ? new[]
            {
                a.GetBoneTransform(HumanBodyBones.RightUpperArm), a.GetBoneTransform(HumanBodyBones.RightLowerArm),
                a.GetBoneTransform(HumanBodyBones.RightHand), a.GetBoneTransform(HumanBodyBones.RightMiddleProximal),
                a.GetBoneTransform(HumanBodyBones.RightThumbProximal)
            }
            : new[]
            {
                a.GetBoneTransform(HumanBodyBones.LeftUpperArm), a.GetBoneTransform(HumanBodyBones.LeftLowerArm),
                a.GetBoneTransform(HumanBodyBones.LeftHand), a.GetBoneTransform(HumanBodyBones.LeftMiddleProximal),
                a.GetBoneTransform(HumanBodyBones.LeftThumbProximal)
            };
        if (RuleLog.Take("MobileCannonHands.ArmBones", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonHands.ArmBones", RuleLog.StatusSeconds,
                $"MobileCannonHands.ArmBones: right {right}, returns {bones.Length} bones");
        }

        return bones;
    }

    /// <summary>
    ///     Turns the hand so the fingers point along <paramref name="fingers" /> and the palm faces
    ///     <paramref name="palm" /> (palm normal = cross(fingers, thumb) x side).
    /// </summary>
    private static void Orient(Transform hand, Transform mid, Transform thumb, float side, Vector3 fingers,
        Vector3 palm)
    {
        if (RuleLog.Take("MobileCannonHands.Orient", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonHands.Orient", RuleLog.StatusSeconds,
                $"MobileCannonHands.Orient(hand={RuleLog.Shown(hand)}, mid={RuleLog.Shown(mid)}, " +
                $"thumb={RuleLog.Shown(thumb)}, side={RuleLog.Shown(side)}, fingers={RuleLog.Shown(fingers)}, " +
                $"palm={RuleLog.Shown(palm)})");
        }

        Vector3 cf = (mid.position - hand.position).normalized;
        Vector3 cn = Vector3.ProjectOnPlane(Vector3.Cross(cf, (thumb.position - hand.position).normalized) * side, cf)
            .normalized;
        Vector3 dn = Vector3.ProjectOnPlane(palm, fingers).normalized;
        if (cn.sqrMagnitude < SmallestSquare || dn.sqrMagnitude < SmallestSquare)
        {
            if (RuleLog.Take("MobileCannonHands.Orient:58", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonHands.Orient:58", RuleLog.StatusSeconds,
                    "MobileCannonHands.Orient: returns because cn.sqrMagnitude < 1e-6f || dn.sqrMagnitude < 1e-6f " +
                    "(line 58)");
            }

            return;
        }

        hand.rotation = Quaternion.LookRotation(fingers, dn) * Quaternion.Inverse(Quaternion.LookRotation(cf, cn)) *
                        hand.rotation;
    }

    /// <summary>
    ///     Two-bone IK: the end bone on the target (or as close as the arm reaches), the elbow towards the hint.
    /// </summary>
    private static void Solve(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 hint)
    {
        if (RuleLog.Take("MobileCannonHands.Solve", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonHands.Solve", RuleLog.StatusSeconds,
                $"MobileCannonHands.Solve(upper={RuleLog.Shown(upper)}, lower={RuleLog.Shown(lower)}, " +
                $"end={RuleLog.Shown(end)}, target={RuleLog.Shown(target)}, hint={RuleLog.Shown(hint)})");
        }

        Vector3 a = upper.position;
        float ab = (lower.position - a).magnitude, bc = (end.position - lower.position).magnitude;
        if (ab < ShortestBone || bc < ShortestBone)
        {
            if (RuleLog.Take("MobileCannonHands.Solve:68", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonHands.Solve:68", RuleLog.StatusSeconds,
                    $"MobileCannonHands.Solve: returns because ab < 1e-4f || bc < 1e-4f (line 68) - " +
                    $"upper={RuleLog.Shown(upper)}, lower={RuleLog.Shown(lower)}, end={RuleLog.Shown(end)}, " +
                    $"target={RuleLog.Shown(target)}, hint={RuleLog.Shown(hint)}");
            }

            return;
        }

        Vector3 to = target - a;
        float at = Mathf.Clamp(to.magnitude, Mathf.Abs(ab - bc) + 1e-3f, ab + bc - 1e-3f);
        Vector3 dir = to.sqrMagnitude > 1e-8f ? to.normalized : upper.forward;
        var n = Vector3.Cross(dir, hint - a);
        if (n.sqrMagnitude < SmallestNormalSquare)
        {
            n = Vector3.Cross(dir, Vector3.up);
        }

        n.Normalize();
        float cosA = Mathf.Clamp((ab * ab + at * at - bc * bc) / (2f * ab * at), -1f, 1f);
        Vector3 elbow = a + Quaternion.AngleAxis(Mathf.Acos(cosA) * Mathf.Rad2Deg, n) * dir * ab;
        upper.rotation = Quaternion.FromToRotation(lower.position - a, elbow - a) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(end.position - lower.position, a + dir * at - lower.position) *
                         lower.rotation;
    }
}
