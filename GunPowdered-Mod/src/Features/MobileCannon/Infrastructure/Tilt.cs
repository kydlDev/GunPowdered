// Tilt.cs - how far a body leans from the ground and from the world's up, and how fast

using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>Roll and pitch (deg) of a body in one physics step, with their rates (rad/s).</summary>
internal readonly record struct Tilt
{
    internal Tilt(Transform body, Vector3 ground, Vector3 spin)
    {
        Forward = body.forward;
        Right = body.right;
        Up = body.up;
        Spin = spin;
        Roll = Lean(ground, Up, Forward);
        Pitch = Lean(ground, Up, Right);
        WorldRoll = Lean(Vector3.up, Up, Forward);
        WorldPitch = Lean(Vector3.up, Up, Right);
        if (RuleLog.Take("Tilt.Tilt", RuleLog.StatusSeconds))
        {
            ModLog.Every("Tilt.Tilt", RuleLog.StatusSeconds,
                $"Tilt.Tilt: {body.name}, roll {Roll:0} (world {WorldRoll:0}), pitch {Pitch:0} (world {WorldPitch:0})");
        }
    }

    internal Vector3 Forward { get; }
    internal Vector3 Right { get; }
    internal Vector3 Up { get; }
    internal Vector3 Spin { get; }
    internal float Roll { get; }
    internal float Pitch { get; }
    internal float WorldRoll { get; }
    internal float WorldPitch { get; }
    internal float RollRate => Vector3.Dot(Spin, Forward);
    internal float PitchRate => Vector3.Dot(Spin, Right);

    private static float Lean(Vector3 reference, Vector3 up, Vector3 axis)
    {
        float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(reference, axis), Vector3.ProjectOnPlane(up, axis),
            axis);
        if (RuleLog.Take("Tilt.Lean", RuleLog.StatusSeconds))
        {
            ModLog.Every("Tilt.Lean", RuleLog.StatusSeconds, $"Tilt.Lean: returns {angle:0} deg");
        }

        return angle;
    }
}
