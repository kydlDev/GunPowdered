// CannonShot.cs - the shot both cannons fire

using GunPowdered.Core;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     Lets a ball fly out of a cannon. Expected outcome: the ball is in the air, creatures near the muzzle heard it.
/// </summary>
internal static class CannonShot
{
    /// <summary>Is there a flight prefab for this ball? Without one the shot would be lost.</summary>
    internal static bool CanFly(string ball)
    {
        bool can = CannonSetup.ProjectileFor(ball) != null;
        ModLog.Verbose($"CannonShot.CanFly: {ball}, returns {can}");
        return can;
    }

    /// <summary>Fires the ball. Expected outcome: true when it flies (false = the prefab has no flight).</summary>
    internal static bool Fly(CannonShotData data, Player p, Transform gun)
    {
        GameObject shot = Object.Instantiate(CannonSetup.ProjectileFor(data.Ball), data.From,
            Quaternion.LookRotation(data.Velocity));
        CannonBallFlight flight = shot.GetComponent<CannonBallFlight>();
        if (flight != null)
        {
            flight.Arm(data.Mobile, data.Ball);
        }

        bool flies = flight != null && flight.Launch(p, gun, data.Velocity, data.Range);

        // D-149: mobs hear it
        GunNoise.Alert(data.From, data.Mobile ? NoiseRules.MobileCannonShotRadius : NoiseRules.CannonShotRadius, p,
            data.Mobile ? "mobile cannon shot" : "hand cannon shot");
        ModLog.Verbose($"CannonShot.Fly: {data}, returns {flies}");
        return flies;
    }
}

/// <summary>One shot: the ball, which gun, from where, how fast and how far it should go (m).</summary>
internal record struct CannonShotData(string Ball, bool Mobile, Vector3 From, Vector3 Velocity, float Range);
