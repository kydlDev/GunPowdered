// MobileCannonWheels.cs - Turns the cannon model's two wheels with the cart's physics wheels (D-104): each ...

using System.Collections.Generic;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     Turns the cannon model's two wheels with the cart's physics wheels (D-104): each visible wheel copies the turn
///     of the physics wheel on its side, measured from how both stood when the cannon was built or loaded.
/// </summary>
internal sealed class MobileCannonWheels : MonoBehaviour
{
    private const double WheelLogSeconds = 5d;

    private const string WheelPrefix = "wheel_";
    private Quaternion[] _offset = new Quaternion[0];
    private Rigidbody[] _physics = new Rigidbody[0];

    private Transform[] _shown = new Transform[0];

    private Quaternion[] _start = new Quaternion[0];

    /// <summary>
    ///     How far the first wheel has turned in total since it was linked, in degrees, summed frame by frame (for the
    ///     test hooks).
    /// </summary>
    internal float TurnedDegrees { get; private set; }

    private void Start()
    {
        Vagon vagon = GetComponent<Vagon>();
        Transform model = transform.Find(MobileCannonSetup.ModelName);
        if (vagon == null || model == null || vagon.m_wheels == null)
        {
            if (RuleLog.Due("MobileCannonWheels.Start:28", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonWheels.Start:28", RuleLog.StatusSeconds,
                    "MobileCannonWheels.Start: returns because vagon == null || model == null || vagon.m_wheels == " +
                        "null (line 28)");
            }

            return;
        }

        var shown = new List<Transform>();
        foreach (Transform t in model)
        {
            if (t.name.StartsWith(WheelPrefix) && !t.name.EndsWith("_tyre"))
            {
                shown.Add(t);
            }
        }

        int n = Mathf.Min(shown.Count, vagon.m_wheels.Length);
        _shown = new Transform[n];
        _physics = new Rigidbody[n];
        _offset = new Quaternion[n];
        _start = new Quaternion[n];
        for (int i = 0; i < n; i++)
        {
            Rigidbody body = vagon.m_wheels[i];
            Transform nearest = Nearest(shown, body.position);

            shown.Remove(nearest);
            _shown[i] = nearest;
            _physics[i] = body;
            _offset[i] = Quaternion.Inverse(body.transform.rotation) * nearest.rotation;
            _start[i] = body.transform.localRotation;
        }

        ModLog.Verbose("MobileCannonWheels: " + n + " wheel(s) linked on " + name);
    }

    private static Transform Nearest(List<Transform> shown, Vector3 to)
    {
        Transform nearest = shown[0];
        foreach (Transform s in shown)
        {
            if ((s.position - to).sqrMagnitude < (nearest.position - to).sqrMagnitude)
            {
                nearest = s;
            }
        }
        ModLog.Verbose($"MobileCannonWheels.Nearest: returns {nearest.name}");
        return nearest;
    }

    private void LateUpdate()
    {
        for (int i = 0; i < _shown.Length; i++)
        {
            if (_shown[i] == null || _physics[i] == null)
            {
                if (RuleLog.Due("MobileCannonWheels.LateUpdate:56", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MobileCannonWheels.LateUpdate:56", RuleLog.StatusSeconds,
                        "MobileCannonWheels.LateUpdate: skips to the next item (continue) because _shown[i] == null " +
                            "|| _physics[i] == null (line 56)");
                }

                continue;
            }

            _shown[i].rotation = _physics[i].transform.rotation * _offset[i];
            Quaternion now = _physics[i].transform.localRotation;
            if (i == 0)
            {
                TurnedDegrees += Quaternion.Angle(_start[i], now);
            }

            _start[i] = now; // the last frame's turn: summed, so full turns are counted too
        }

        float turned = TurnedDegrees;
        if (RuleLog.IsOn() && _shown.Length > 0)
        {
            ModLog.Every("mobilecannon-wheels-" + GetInstanceID(), WheelLogSeconds,
                "MobileCannonWheels: " + name + " wheels turned up to " + turned.ToString("0")
                    + " deg since linked");
        }
    }
}
