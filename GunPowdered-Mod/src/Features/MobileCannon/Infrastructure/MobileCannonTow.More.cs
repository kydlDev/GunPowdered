// MobileCannonTow.More.cs - Mobile cannon tow, second half (G04 split)

using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>Mobile cannon tow, second half (G04 split).</summary>
internal partial class MobileCannonTow
{
    private const float RayStartHeight = 0.5f;
    private const float RayLength = 3f;
    private const float TippedOverUp = 0.3f;
    private const float PitchShare = 0.6f;
    private const float HeldSpinShare = 0.6f;
    private const float HoldLogSeconds = 0.5f;
    private const double SlipLogSeconds = 0.5d;
    private const float LostGraceSeconds = 10f;
    private const float DefaultBreakForce = 40000f;
    private const float ForceShare = 4f;
    private const float JointSlack = 0.001f;
    private const float DefaultSpring = 5000f;
    private const float DefaultDamping = 1000f;
    private const float DampingShare = 2f;

    private Rigidbody _body;
    private float _hookDrop;

    private long _lastCannonOwner = -1L, _lastAnimalOwner = -1L;
    private float _lastHoldLog = -99f, _lastAnimalYaw, _animalTurnRate;

    private AsksvinReverse _reverse;
    private float _spinBefore;

    /// <summary>
    ///     Largest roll / pitch (deg, from the ground's tilt) and angular speed (rad/s) seen while towed here, and how
    ///     often the hard limit held it.
    /// </summary>
    internal float MaxRollSeen { get; private set; }

    internal float MaxPitchSeen { get; private set; }
    internal float MaxSpinSeen { get; private set; }
    internal int Holds { get; private set; }
    internal int Flips { get; private set; }

    /// <summary>Physics steps in which an obstacle pushed the towed cart aside (MobileCannonDodge).</summary>
    internal int Dodges { get; private set; }

    /// <summary>
    ///     How often the cannon was slowed to the Asksvin's speed + <see cref="AsksvinTowRules.MaxTowSlip" />, and the
    ///     fastest relative speed seen (m/s).
    /// </summary>
    internal int Slips { get; private set; }

    internal float MaxSlipSeen { get; private set; }

    /// <summary>
    ///     Where the joint's hook is now, in the animal's space (D-143: lowered by the ground under it,
    ///     MobileCannonTowSlope).
    /// </summary>
    internal Vector3 HookNow => MobileCannonTowSlope.HookAt(_hookDrop);

    private void FixedUpdate()
    {
        bool towing = _joint != null && Animal != null && IsValid && _nview.IsOwner();
        if (towing && _body == null)
        {
            _body = GetComponent<Rigidbody>();
        }

        if (towing && _body != null)
        {
            LimitSlip();
            Dodges += MobileCannonDodge.Apply(_body, transform) != 0f ? 1 : 0;
            MeasureAnimalTurn();
            KeepUpright(new Tilt(transform, GroundNormal(), _body.angularVelocity));
        }

        if (RuleLog.Due("MobileCannonTow.FixedUpdate", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.FixedUpdate", RuleLog.StatusSeconds,
                $"MobileCannonTow.FixedUpdate: towing here {towing}, holds {Holds}, flips {Flips}");
        }
    }

    /// <summary>The animal turns by its transform, its body reports no angular velocity.</summary>
    private void MeasureAnimalTurn()
    {
        float yaw = Animal.transform.eulerAngles.y;
        _animalTurnRate = Mathf.DeltaAngle(_lastAnimalYaw, yaw) / Time.fixedDeltaTime;
        _lastAnimalYaw = yaw;
        if (RuleLog.Due("MobileCannonTow.MeasureAnimalTurn", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.MeasureAnimalTurn", RuleLog.StatusSeconds,
                $"MobileCannonTow.MeasureAnimalTurn: yaw {yaw:0}, {_animalTurnRate:0} deg/s");
        }
    }

    private Vector3 GroundNormal()
    {
        bool found = Physics.Raycast(_body.worldCenterOfMass + Vector3.up * RayStartHeight, Vector3.down,
            out RaycastHit hit, RayLength, LayerMask.GetMask("terrain"), QueryTriggerInteraction.Ignore);
        Vector3 normal = found ? hit.normal : Vector3.up;
        if (RuleLog.Due("MobileCannonTow.GroundNormal", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.GroundNormal", RuleLog.StatusSeconds,
                $"MobileCannonTow.GroundNormal: terrain below {found}, returns {normal:0.00}");
        }

        return normal;
    }

    /// <summary>A spring and damper towards the ground's tilt first, then the hard limit.</summary>
    private void KeepUpright(Tilt tilt)
    {
        MaxRollSeen = Mathf.Max(MaxRollSeen, Mathf.Abs(tilt.Roll));
        MaxPitchSeen = Mathf.Max(MaxPitchSeen, Mathf.Abs(tilt.Pitch));
        MaxSpinSeen = Mathf.Max(MaxSpinSeen, tilt.Spin.magnitude);
        Flips += tilt.Up.y < TippedOverUp ? 1 : 0;
        _body.AddTorque(tilt.Forward * AsksvinTowRules.UprightAccel(tilt.Roll, tilt.RollRate), ForceMode.Acceleration);
        const float band = AsksvinTowRules.MaxPitch * PitchShare;
        if (Mathf.Abs(tilt.Pitch) > band)
        {
            float beyond = tilt.Pitch - Mathf.Sign(tilt.Pitch) * band;
            _body.AddTorque(tilt.Right * AsksvinTowRules.UprightAccel(beyond, tilt.PitchRate),
                ForceMode.Acceleration);
        }

        // the hard limit is against WORLD up as well: relative to the ground alone a 39 degree side slope allowed 25 +
        // 39 = 64 degrees and the cannon went over on the template's mountain cliff (a9cliff4: roll 61, pitch 75, 12
        // flipped frames). The tighter of the two wins.
        float rollOver = AsksvinTowRules.Tighter(AsksvinTowRules.Excess(tilt.Roll, AsksvinTowRules.MaxRoll),
            AsksvinTowRules.Excess(tilt.WorldRoll, AsksvinTowRules.MaxWorldRoll));
        float pitchOver = AsksvinTowRules.Tighter(AsksvinTowRules.Excess(tilt.Pitch, AsksvinTowRules.MaxPitch),
            AsksvinTowRules.Excess(tilt.WorldPitch, AsksvinTowRules.MaxWorldPitch));
        if (rollOver != 0f || pitchOver != 0f)
        {
            HoldBack(tilt, rollOver, pitchOver);
        }

        if (RuleLog.Due("MobileCannonTow.KeepUpright", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.KeepUpright", RuleLog.StatusSeconds,
                $"MobileCannonTow.KeepUpright: roll {tilt.Roll:0} over by {rollOver:0}, pitch {tilt.Pitch:0} over by " +
                $"{pitchOver:0} deg");
        }
    }

    private void HoldBack(Tilt tilt, float rollOver, float pitchOver)
    {
        // at once: MoveRotation waits a step, and a tree or the joint pushes it past again meanwhile (a9miss1: 56 deg)
        _body.rotation = Quaternion.AngleAxis(-rollOver, tilt.Forward) * Quaternion.AngleAxis(-pitchOver, tilt.Right) *
                         _body.rotation;
        Vector3 w = tilt.Spin;
        if (tilt.PitchRate * pitchOver > 0f)
        {
            w -= tilt.Right * tilt.PitchRate;
        }

        if (rollOver != 0f)
        {
            // past the limit: no more roll spin at all (the 0.6 damping still flipped it for a frame, a9g16g)
            w -= tilt.Forward * Vector3.Dot(w, tilt.Forward);
        }

        _body.angularVelocity = w * HeldSpinShare; // a held yank loses its spin too, or the next step tips it again
        Holds++;
        if (Time.time - _lastHoldLog >= HoldLogSeconds)
        {
            _lastHoldLog = Time.time;
            ReportHold(tilt, w.magnitude);
        }

        if (RuleLog.Due("MobileCannonTow.HoldBack", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.HoldBack", RuleLog.StatusSeconds,
                $"MobileCannonTow.HoldBack: roll over by {rollOver:0}, pitch over by {pitchOver:0} deg, hold {Holds}");
        }
    }

    private void ReportHold(Tilt tilt, float spin)
    {
        Rigidbody ab = Animal.GetComponent<Rigidbody>();
        Vector3 cannon = Vector3.ProjectOnPlane(_body.linearVelocity, Vector3.up);
        Vector3 animal = ab != null ? Vector3.ProjectOnPlane(ab.linearVelocity, Vector3.up) : Vector3.zero;
        float yaw = Vector3.SignedAngle(Vector3.ProjectOnPlane(tilt.Forward, Vector3.up),
            Vector3.ProjectOnPlane(Animal.transform.forward, Vector3.up), Vector3.up);
        ModLog.Info($"MobileCannonTow: {name} tilt held - roll {tilt.Roll:0} deg (world {tilt.WorldRoll:0}) (rate " +
                    $"{tilt.RollRate * Mathf.Rad2Deg:0} deg/s), pitch {tilt.Pitch:0} (world {tilt.WorldPitch:0}) " +
                    $"deg, spin {spin:0.0} rad/s, cannon {cannon.magnitude:0.0} m/s, asksvin {animal.magnitude:0.0} " +
                    $"m/s turning {_animalTurnRate:0} deg/s, yaw to the animal {yaw:0} deg, joint force " +
                    $"{_joint.currentForce.magnitude:0} N, holds {Holds}");
    }

    private void OnDestroy()
    {
        if (RuleLog.Due("MobileCannonTow.OnDestroy", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.OnDestroy", RuleLog.StatusSeconds,
                $"MobileCannonTow.OnDestroy: tick {System.Environment.TickCount}");
        }

        DropJoint();
    }

    private void OnJointBreak(float force)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTow.OnJointBreak(force={RuleLog.Shown(force)})");
        }

        if (_joint == null || !IsValid || !_nview.IsOwner())
        {
            if (RuleLog.Due("MobileCannonTow.OnJointBreak:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.OnJointBreak:1", RuleLog.StatusSeconds,
                    $"MobileCannonTow.OnJointBreak: returns because _joint == null || !IsValid || !_nview.IsOwner() " +
                        $"- force={RuleLog.Shown(force)}, _joint={RuleLog.Shown(_joint)}");
            }

            return;
        }

        _joint = null;
        if (_massOn != null)
        {
            _massOn.SetExtraMass(0f);
        }

        _massOn = null;
        Unhitch("the tow joint broke at " + force.ToString("0") + " N");
    }

    internal void ResetTiltStats()
    {
        if (RuleLog.Due("MobileCannonTow.ResetTiltStats", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.ResetTiltStats", RuleLog.StatusSeconds,
                $"MobileCannonTow.ResetTiltStats: tick {System.Environment.TickCount}");
        }

        MaxRollSeen = 0f;
        MaxPitchSeen = 0f;
        MaxSpinSeen = 0f;
        Holds = 0;
        Flips = 0;
        Slips = 0;
        MaxSlipSeen = 0f;
        Dodges = 0;
    }

    /// <summary>
    ///     A cannon wedged on a tree is flung free by the stretched joint (a19full: 48-62 m/s next to a 9 m/s Asksvin,
    ///     then it went over): its speed relative to the Asksvin is cut to <see cref="AsksvinTowRules.MaxTowSlip" />
    ///     every physics step.
    /// </summary>
    private void LimitSlip()
    {
        Rigidbody ab = Animal.GetComponent<Rigidbody>();
        if (ab == null)
        {
            if (RuleLog.Due("MobileCannonTow.LimitSlip:nobody", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.LimitSlip:nobody", RuleLog.StatusSeconds,
                    $"MobileCannonTow.LimitSlip: returns because the Asksvin has no Rigidbody (ab == null) - " +
                        $"ab={RuleLog.Shown(ab)}");
            }

            return;
        }

        Vector3 rel = _body.linearVelocity - ab.linearVelocity;
        float speed = rel.magnitude;
        MaxSlipSeen = Mathf.Max(MaxSlipSeen, speed);
        float scale = AsksvinTowRules.SlipScale(speed, AsksvinTowRules.MaxTowSlip);
        if (scale >= 1f)
        {
            if (RuleLog.Due("MobileCannonTow.LimitSlip:within", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.LimitSlip:within", RuleLog.StatusSeconds,
                    $"MobileCannonTow.LimitSlip: returns because the relative speed {speed:0.0} m/s is within " +
                        $"{AsksvinTowRules.MaxTowSlip} m/s (scale >= 1f)");
            }

            return;
        }

        _body.linearVelocity = ab.linearVelocity + rel * scale;
        Slips++;
        if (ModLog.IsDue("MobileCannonTow.LimitSlip:cut", SlipLogSeconds))
        {
            ModLog.Decision("mobile cannon slip", "cut",
                $"relative {speed:0.0} m/s -> {AsksvinTowRules.MaxTowSlip:0.0} m/s, cannon " +
                    $"{_body.linearVelocity.magnitude:0.0} m/s, asksvin {ab.linearVelocity.magnitude:0.0} m/s, cuts " +
                    $"{Slips}");
        }
    }

    /// <summary>
    ///     Diagnostics for the two-client hand-over: logs every change of the cannon's or the towing animal's owner as
    ///     this client sees it.
    /// </summary>
    private void LogOwners()
    {
        long cannon = _nview.GetZDO().GetOwner();
        long animal = Animal != null && Animal.View != null && Animal.View.IsValid()
            ? Animal.View.GetZDO().GetOwner()
            : 0L;
        if (cannon == _lastCannonOwner && animal == _lastAnimalOwner)
        {
            if (RuleLog.Due("MobileCannonTow.LogOwners:303", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.LogOwners:303", RuleLog.StatusSeconds,
                    "MobileCannonTow.LogOwners: returns because cannon == _lastCannonOwner && animal == " +
                        "_lastAnimalOwner (line 303)");
            }

            return;
        }

        ModLog.Info("MobileCannonTow: " + name + " owners - cannon " + _lastCannonOwner + " -> " + cannon +
                    ", animal " + _lastAnimalOwner + " -> " + animal
                    + " (me " + ZDOMan.GetSessionID() + ", joint " + (_joint != null) + ")");
        _lastCannonOwner = cannon;
        _lastAnimalOwner = animal;
    }

    private void OwnerTick()
    {
        bool loaded = Animal != null;
        if (loaded)
        {
            _lostSince = -1f;
        }

        if (!loaded)
        {
            WaitForAnimal();
        }
        else if (!AsksvinTowRules.KeepsTowing(Animal.View != null && Animal.View.IsValid(),
                     Animal.Animal == null || Animal.Animal.IsDead(), Animal.Harnessed))
        {
            Unhitch("animal dead or without harness");
        }
        else if (AsksvinTowRules.OwnerMove(ZDOMan.GetSessionID(), ZDOMan.GetSessionID(),
                     Animal.View.GetZDO().GetOwner()) == "push")
        {
            // the client that moves the animal simulates the cannon too
            long animalOwner = Animal.View.GetZDO().GetOwner();
            DropJoint();
            _nview.GetZDO().SetOwner(animalOwner);
            ModLog.Info("MobileCannonTow: " + name + " handed over to the animal's owner " + animalOwner);
        }
        else
        {
            Tow();
        }

        if (RuleLog.Due("MobileCannonTow.OwnerTick", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.OwnerTick", RuleLog.StatusSeconds,
                $"MobileCannonTow.OwnerTick: animal loaded {Animal != null}, joint {_joint != null}");
        }
    }

    /// <summary>
    ///     The animal is not loaded here (yet, e.g. right after a world load): give it some seconds before giving up.
    /// </summary>
    private void WaitForAnimal()
    {
        if (_lostSince < 0f)
        {
            _lostSince = Time.time;
        }

        float lost = Time.time - _lostSince;
        if (lost > LostGraceSeconds)
        {
            Unhitch("no Asksvin with this harness loaded for 10 s");
        }

        if (RuleLog.Due("MobileCannonTow.WaitForAnimal", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.WaitForAnimal", RuleLog.StatusSeconds,
                $"MobileCannonTow.WaitForAnimal: not loaded for {lost:0.0} s");
        }
    }

    private void Tow()
    {
        if (_joint == null)
        {
            MakeJoint();
        }

        _hookDrop = MobileCannonTowSlope.FollowGround(_joint, Animal.transform, _hookDrop); // D-143
        if (_reverse == null)
        {
            _reverse = Animal.GetComponent<AsksvinReverse>();
        }

        Rigidbody b = GetComponent<Rigidbody>();
        MobileCannonTowSlope.KeepStraightBacking(b, transform, Ring, Animal.transform, _reverse); // D-144
        MaxSpeedSeen = Mathf.Max(MaxSpeedSeen, FlatSpeed(b));
        AnimalMaxSpeed = Mathf.Max(AnimalMaxSpeed, FlatSpeed(Animal.GetComponent<Rigidbody>()));
        string logKey = "tow-align-" + GetInstanceID();
        if (Ring != null && RuleLog.Due(logKey, RuleLog.StatusSeconds))
        {
            // D-143: cart tip vs harness end
            ModLog.Every(logKey, RuleLog.StatusSeconds,
                $"MobileCannonTow.Tow: {name} {Animal.AlignReport(Ring.position)}");
        }
    }

    private static float FlatSpeed(Rigidbody body)
    {
        float speed = body != null ? Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude : 0f;
        if (RuleLog.Due("MobileCannonTow.FlatSpeed", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.FlatSpeed", RuleLog.StatusSeconds,
                $"MobileCannonTow.FlatSpeed: returns {speed:0.0} m/s");
        }

        return speed;
    }

    private void MakeJoint()
    {
        Rigidbody animalBody = Animal.GetComponent<Rigidbody>();
        if (animalBody == null || Ring == null)
        {
            if (RuleLog.Due("MobileCannonTow.MakeJoint:355", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.MakeJoint:355", RuleLog.StatusSeconds,
                    $"MobileCannonTow.MakeJoint: returns because animalBody == null || _ring == null (line 355) - " +
                        $"animalBody={RuleLog.Shown(animalBody)}, ring={RuleLog.Shown(Ring)}");
            }

            return;
        }

        _joint = gameObject.AddComponent<ConfigurableJoint>();
        _joint.autoConfigureConnectedAnchor = false;
        _joint.anchor = transform.InverseTransformPoint(Ring.position);
        _hookDrop = 0f;
        _joint.connectedAnchor = HookNow;
        _joint.breakForce = _vagon != null ? _vagon.m_breakForce * ForceShare : DefaultBreakForce;
        // x and y stay Limited with the cart's soft spring (Locked was tried in a9fix1: the snap's 0.15 m correction
        // kicked the cannon over at the hitch). The few cm of sag are hidden: the harness model's hook ring and chain
        // end ride the cannon's tow ring (AsksvinHarness skin, third bone).
        _joint.xMotion = ConfigurableJointMotion.Limited;
        _joint.yMotion = ConfigurableJointMotion.Limited;
        _joint.zMotion = ConfigurableJointMotion.Locked;
        _joint.linearLimit = new SoftJointLimit { limit = JointSlack };
        // 4x the cart's spring: with the cart's own the ring stretched up to 1 m off the hook in 90 degree turns at
        // full speed (a9fix2 log)
        _joint.linearLimitSpring = new SoftJointLimitSpring
        {
            spring = (_vagon != null ? _vagon.m_spring : DefaultSpring) * ForceShare,
            damper = (_vagon != null ? _vagon.m_springDamping : DefaultDamping) * DampingShare
        };
        _joint.connectedBody = animalBody;
        Rigidbody own = GetComponent<Rigidbody>();
        if (own != null)
        {
            _spinBefore = own.maxAngularVelocity;
            own.maxAngularVelocity = AsksvinTowRules.MaxTowSpin;
        } // a yank cannot spin it past the keeper in one physics step (a9g16g: roll 78 on the cliff)

        _massOn = Animal.Animal;
        if (_massOn != null)
        {
            _massOn.SetExtraMass(ModSettings.MobileCannonTowExtraMass
                .Value); // like the cart's m_playerExtraPullMass: the cannon must not hold the Asksvin back (D-105)
        }

        ModLog.Info("MobileCannonTow: " + name + " joint to " + Animal.name + ", ring " +
                    _joint.anchor.ToString("0.00") + ", hook " + _joint.connectedAnchor.ToString("0.00") + ", " +
                    ClevisReport(Animal.transform));
    }

    private void DropJoint()
    {
        if (RuleLog.Due("MobileCannonTow.DropJoint", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.DropJoint", RuleLog.StatusSeconds,
                $"MobileCannonTow.DropJoint - tick {System.Environment.TickCount}");
        }

        if (_joint != null)
        {
            Destroy(_joint);
        }

        _joint = null;
        Rigidbody own = GetComponent<Rigidbody>();
        if (own != null && _spinBefore > 0f)
        {
            own.maxAngularVelocity = _spinBefore;
        }

        if (_massOn != null)
        {
            _massOn.SetExtraMass(0f);
        }

        _massOn = null;
    }

    private float Speed()
    {
        if (RuleLog.Due("MobileCannonTow.Speed", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.Speed", RuleLog.StatusSeconds,
                $"MobileCannonTow.Speed - tick {System.Environment.TickCount}");
        }

        Rigidbody b = GetComponent<Rigidbody>();
        float speedResult = b != null ? b.linearVelocity.magnitude : 0f;
        if (RuleLog.Due("MobileCannonTow.Speed:405", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.Speed:405", RuleLog.StatusSeconds,
                $"MobileCannonTow.Speed: returns {speedResult} (line 405)");
        }

        return speedResult;
    }
}
