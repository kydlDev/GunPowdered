// GrenadeLanded.cs - the grenade that lies on the ground while its fuse burns

using GunPowdered.Integrations.Valheim;
using System;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Infrastructure;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Features.Grenades.Infrastructure;

/// <summary>
///     Builds the look and the body of a landed grenade. Expected outcome: the thrown model with one round collider.
/// </summary>
internal static class GrenadeLanded
{
    private const float BallRadius = 0.12f;
    private const float BallMass = 2f;
    private const float BallAngularDamping = 5f;

    /// The pot's centre above its bottom (the model's origin), so the hand copy sits where the vanilla bomb's ball was.
    internal const float PotCentreHeight = 0.065f;

    internal static void AddLandedLook(GameObject landed, Transform model)
    {
        if (model != null)
        {
            GameObject look = Object.Instantiate(model.gameObject, landed.transform);
            look.name = "gp_model";
            look.transform.localPosition = Vector3.up * PotCentreHeight;
            look.transform.localRotation = Quaternion.identity;
            PrefabParts.RemoveAll<Collider>(look);
            foreach (Renderer r in look.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = true;
            }
        }

        ModLog.Verbose($"GrenadeLanded.AddLandedLook: model there {model != null}");
    }

    /// <summary>It drops and lies where it landed, it does not roll off down a slope.</summary>
    internal static void AddLandedBody(GameObject landed)
    {
        SphereCollider ball = landed.AddComponent<SphereCollider>();
        ball.radius = BallRadius;
        ball.center = Vector3.up * BallRadius;
        Rigidbody body = landed.AddComponent<Rigidbody>();
        body.mass = BallMass;
        body.linearDamping = 1f;
        body.angularDamping = BallAngularDamping;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints = RigidbodyConstraints.FreezeRotation;
        ZSyncTransform sync = landed.AddComponent<ZSyncTransform>();
        sync.m_syncPosition = true;
        sync.m_syncRotation = true;
        ModLog.Verbose($"GrenadeLanded.AddLandedBody: {BallMass} kg, radius {BallRadius} m");
    }
}
