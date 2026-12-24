// GrenadeAim.cs - The game side of the new Spiked Grenade controls (D-050): the left button held = ...

using System;
using System.Globalization;
using GunPowdered.Configuration;
using GunPowdered.Features.Grenades.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Grenades.Infrastructure;

/// <summary>
///     The game side of the new Spiked Grenade controls (D-050): the left button held = aiming (the camera stays, the
///     mouse moves the landing spot), letting go throws onto that spot, the right button while aiming cancels. The
///     Harmony patches only call FilterControls / FilterLook / AimFor; the decisions are GrenadeAimRules, AimSpot and
///     LaunchSolver (pure, unit tested). Local player only, only with a grenade in hand.
/// </summary>
internal static class GrenadeAim
{
    private const float OutOfReachLogSeconds = 2f;
    private const float SmallestSquare = 1e-6f;
    private const float RayStartHeight = 30f;
    private const float RayLength = 80f;

    /// How long the chosen spot stays the aim after the release: the throw animation delays the real launch by a
    /// moment.
    private const float LatchSeconds = 2f;

    private const float DefaultStartDistance = 8f;

    private static AimPhase _phase = AimPhase.Idle;
    private static AimSpot _spot;
    private static Vector3 _forward = Vector3.forward;
    private static Vector3 _latchedTarget;
    private static float _latchedUntil;
    private static bool _testHold, _testBlock, _testActive;
    private static Vector2 _testMouse;

    /// <summary>
    ///     True while the left button is held on a grenade and the landing spot is being chosen (the preview then
    ///     follows the spot).
    /// </summary>
    internal static bool Aiming => _phase == AimPhase.Aiming;

    /// <summary>
    ///     The landing spot in the world: where the thrower aims while Aiming, or the spot just chosen until the latch
    ///     runs out; null otherwise.
    /// </summary>
    internal static Vector3? Target
    {
        get
        {
            if (_phase == AimPhase.Aiming && Player.m_localPlayer != null)
            {
                return TargetPoint(Player.m_localPlayer, _spot);
            }

            return Time.time < _latchedUntil ? _latchedTarget : null;
        }
    }

    /// <summary>
    ///     Test input (TestLab): from now on the grenade controls come from these instead of the real mouse, until
    ///     cleared.
    /// </summary>
    internal static void SetTestInput(bool active, bool hold, bool block)
    {
        _testActive = active;
        _testHold = hold;
        _testBlock = block;
        if (!active)
        {
            _testMouse = Vector2.zero;
        }

        ModLog.Verbose("GrenadeAim: test input " + (active ? "on, hold " + hold + ", block " + block : "off"));
    }

    /// <summary>
    ///     The aiming as a line for the TestLab: phase, the chosen spot and its flat distance from the player.
    /// </summary>
    internal static string Describe()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"GrenadeAim.Describe - tick {Environment.TickCount}");
        }

        Vector3? t = Target;
        Player p = Player.m_localPlayer;
        string where = t.HasValue && p != null
            ? "target " + t.Value.ToString("0.0") + ", " + Vector2
                .Distance(new Vector2(p.transform.position.x, p.transform.position.z),
                    new Vector2(t.Value.x, t.Value.z)).ToString("0.0", CultureInfo.InvariantCulture) + " m"
            : "no target";
        string describe = _phase + ", spot " + _spot + ", " + where;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"GrenadeAim.Describe: returns {describe} (line 58)");
        }

        return describe;
    }

    /// <summary>
    ///     Test input: mouse movement the next look filter treats as the player's own (right, up in game mouse units).
    /// </summary>
    internal static void AddTestMouse(float right, float up)
    {
        _testMouse += new Vector2(right, up);
        ModLog.Verbose("GrenadeAim: test mouse " + _testMouse.ToString("0.0"));
    }

    /// <summary>
    ///     Resets the aiming (menu opened, weapon changed, test cleanup). Expected outcome: Idle, no latch.
    /// </summary>
    internal static void Reset(string why)
    {
        if (_phase != AimPhase.Idle)
        {
            ModLog.State("grenade aim", _phase.ToString(), AimPhase.Idle.ToString(), why);
        }

        _phase = AimPhase.Idle;
        _latchedUntil = 0f;
    }

    /// <summary>
    ///     Player.SetControls prefix: runs the aim rules on the player's buttons and rewrites them (the left button is
    ///     held back until the release, then it is one attack press; the block is off while aiming). Expected outcome:
    ///     untouched buttons for anything but a grenade in hand.
    /// </summary>
    internal static void FilterControls(Player player, ref bool attack, ref bool attackHold, ref bool block,
        ref bool blockHold)
    {
        if (RuleLog.Take("GrenadeAim.FilterControls", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeAim.FilterControls", RuleLog.StatusSeconds,
                $"GrenadeAim.FilterControls(player={RuleLog.Shown(player)}, attack={RuleLog.Shown(attack)}, " +
                $"attackHold={RuleLog.Shown(attackHold)}, block={RuleLog.Shown(block)}, " +
                $"blockHold={RuleLog.Shown(blockHold)})");
        }

        if (!Applies(player))
        {
            if (_phase != AimPhase.Idle)
            {
                Reset("no grenade in hand, menu open or feature off");
            }

            if (RuleLog.Take("GrenadeAim.FilterControls:86", RuleLog.StatusSeconds))
            {
                ModLog.Every("GrenadeAim.FilterControls:86", RuleLog.StatusSeconds,
                    $"GrenadeAim.FilterControls: returns (line 86) - player={RuleLog.Shown(player)}, " +
                    $"attack={RuleLog.Shown(attack)}, attackHold={RuleLog.Shown(attackHold)}, " +
                    $"block={RuleLog.Shown(block)}, blockHold={RuleLog.Shown(blockHold)}");
            }

            return;
        }

        // TestLab: the buttons are the test's, the real ones would override a synthetic press every physics step
        UseTestButtons(ref attack, ref attackHold, ref block, ref blockHold);

        AimStep step = GrenadeAimRules.Next(_phase, attack || attackHold, block);
        if (step.Happened != AimEvent.None)
        {
            Handle(player, step.Happened);
        }

        _phase = step.Next;
        if (!step.Intercept)
        {
            if (RuleLog.Take("GrenadeAim.FilterControls:98", RuleLog.StatusSeconds))
            {
                ModLog.Every("GrenadeAim.FilterControls:98", RuleLog.StatusSeconds,
                    $"GrenadeAim.FilterControls: returns because !step.Intercept (line 98) - " +
                    $"player={RuleLog.Shown(player)}, attack={RuleLog.Shown(attack)}, " +
                    $"attackHold={RuleLog.Shown(attackHold)}, block={RuleLog.Shown(block)}, " +
                    $"blockHold={RuleLog.Shown(blockHold)}");
            }

            return;
        }

        attack = step.Attack;
        attackHold = false;
        if (step.SuppressBlock)
        {
            block = false;
            blockHold = false;
        }
    }

    private static void UseTestButtons(ref bool attack, ref bool attackHold, ref bool block, ref bool blockHold)
    {
        if (_testActive)
        {
            attack = false;
            attackHold = _testHold;
            block = _testBlock;
            blockHold = _testBlock;
        }

        if (RuleLog.Take("GrenadeAim.UseTestButtons", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeAim.UseTestButtons", RuleLog.StatusSeconds,
                $"GrenadeAim.UseTestButtons: test buttons {_testActive}, attack {attack}, hold {attackHold}, block " +
                $"{block}");
        }
    }

    /// <summary>
    ///     Player.SetMouseLook prefix: while aiming the mouse moves the landing spot and the camera does not turn (the
    ///     look is zeroed). Expected outcome: the spot moved by this frame's mouse movement, or nothing when not
    ///     aiming.
    /// </summary>
    internal static void FilterLook(Player player, ref Vector2 look)
    {
        if (RuleLog.Take("GrenadeAim.FilterLook", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeAim.FilterLook", RuleLog.StatusSeconds,
                $"GrenadeAim.FilterLook(player={RuleLog.Shown(player)}, look={RuleLog.Shown(look)})");
        }

        if (_phase != AimPhase.Aiming || player != Player.m_localPlayer)
        {
            if (RuleLog.Take("GrenadeAim.FilterLook:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("GrenadeAim.FilterLook:1", RuleLog.StatusSeconds,
                    $"GrenadeAim.FilterLook: returns because _phase != AimPhase.Aiming || player != " +
                    $"Player.m_localPlayer - player={RuleLog.Shown(player)}, look={RuleLog.Shown(look)}, " +
                    $"_phase={RuleLog.Shown(_phase)}");
            }

            return;
        }

        Vector2 mouse = _testActive ? _testMouse : look;
        _testMouse = Vector2.zero;
        if (mouse != Vector2.zero)
        {
            _spot = _spot.Move(mouse.x, mouse.y, Tuning());
        }

        look = Vector2.zero;
    }

    /// <summary>
    ///     Humanoid.GetAimDir postfix: the direction that lands the grenade on the chosen spot from the given spawn
    ///     point (already turned back by the attack's launch angle, which the game adds afterwards). Expected outcome:
    ///     false when there is no chosen spot (the look direction stays).
    /// </summary>
    internal static bool AimFor(Vector3 spawn, float launchAngle, out Vector3 aim)
    {
        aim = Vector3.zero;
        Vector3? target = Target;
        if (!target.HasValue)
        {
            if (RuleLog.Take("GrenadeAim.AimFor:130", RuleLog.StatusSeconds))
            {
                ModLog.Every("GrenadeAim.AimFor:130", RuleLog.StatusSeconds,
                    $"GrenadeAim.AimFor: returns false because !target.HasValue (line 130) - " +
                    $"spawn={RuleLog.Shown(spawn)}, launchAngle={RuleLog.Shown(launchAngle)}");
            }

            return false;
        }

        LaunchSolution s = LaunchSolver.Solve(ToArc(spawn), ToArc(target.Value), ModSettings.GrenadeSpeed.Value,
            ModSettings.GrenadeGravity.Value, Time.fixedDeltaTime);
        aim = new Vector3(s.Direction.X, s.Direction.Y, s.Direction.Z);
        if (launchAngle != 0f)
        {
            aim = Quaternion.AngleAxis(-launchAngle, Vector3.Cross(Vector3.up, aim)) * aim;
        }

        if (RuleLog.IsOn() && !s.Reachable && ModLog.IsDue("grenade aim out of reach", OutOfReachLogSeconds))
        {
            ModLog.Every("grenade aim out of reach", OutOfReachLogSeconds,
                "the spot " + target.Value.ToString("0.0") +
                " is beyond the throw; aiming as far towards it as possible ("
                + s.ElevationDegrees.ToString("0.0") +
                " deg)");
        }

        return true;
    }

    private static void Handle(Player player, AimEvent happened)
    {
        switch (happened)
        {
            case AimEvent.Started:
                Begin(player);
                if (RuleLog.Take("GrenadeAim.Handle:145", RuleLog.StatusSeconds))
                {
                    ModLog.Every("GrenadeAim.Handle:145", RuleLog.StatusSeconds,
                        $"GrenadeAim.Handle: leaves the loop / case (break) (line 145) - " +
                        $"player={RuleLog.Shown(player)}, happened={RuleLog.Shown(happened)}");
                }

                break;

            case AimEvent.Thrown:
                _latchedTarget = TargetPoint(player, _spot);
                _latchedUntil = Time.time + LatchSeconds;
                ModLog.Info("GrenadeAim: thrown onto " + _latchedTarget.ToString("0.0") + " (spot " + _spot + ")");
                break;
            case AimEvent.Cancelled:
                _latchedUntil = 0f;
                ModLog.Info($"GrenadeAim: cancelled with the right button, nothing thrown - " +
                            $"player={RuleLog.Shown(player)}, happened={RuleLog.Shown(happened)}");
                break;
            default:
                ModLog.Verbose("GrenadeAim: nothing to do for " + happened);
                break;
        }
    }

    // the spot starts where the arc already points, the camera direction is frozen for the whole aim
    private static void Begin(Player player)
    {
        Vector3 look = player.GetLookDir();
        _forward = new Vector3(look.x, 0f, look.z);
        _forward = _forward.sqrMagnitude > SmallestSquare ? _forward.normalized : player.transform.forward;
        Vector3? landing = ThrowArcView.LastLanding;
        float distance = DefaultStartDistance;
        if (landing.HasValue)
        {
            Vector3 d = landing.Value - player.transform.position;
            distance = new Vector2(d.x, d.z).magnitude;
        }

        _spot = AimSpot.Start(distance, Tuning());
        _latchedUntil = 0f;
        ModLog.Info("GrenadeAim: aiming started at " + _spot +
                    (landing.HasValue ? " (where the arc pointed)" : " (no arc yet, default distance)"));
    }

    private static bool Applies(Player player)
    {
        if (RuleLog.Take("GrenadeAim.Applies", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeAim.Applies", RuleLog.StatusSeconds,
                $"GrenadeAim.Applies(player={RuleLog.Shown(player)})");
        }

        if (!IsLivingLocal(player))
        {
            if (RuleLog.Take("GrenadeAim.Applies:2", RuleLog.StatusSeconds))
            {
                ModLog.Every("GrenadeAim.Applies:2", RuleLog.StatusSeconds,
                    $"GrenadeAim.Applies: returns false because player == null || player != Player.m_localPlayer || " +
                    $"player.IsDead() - player={RuleLog.Shown(player)}");
            }

            return false;
        }

        if (!ModSettings.FeatureOn(ModSettings.EnableGrenades))
        {
            if (RuleLog.Take("GrenadeAim.Applies:183", RuleLog.StatusSeconds))
            {
                ModLog.Every("GrenadeAim.Applies:183", RuleLog.StatusSeconds,
                    "GrenadeAim.Applies: returns false because !ModSettings.FeatureOn(ModSettings.EnableGrenades) " +
                    "(line 183)");
            }

            return false;
        }

        if (InventoryGui.IsVisible() || Menu.IsVisible())
        {
            if (RuleLog.Take("GrenadeAim.Applies:184", RuleLog.StatusSeconds))
            {
                ModLog.Every("GrenadeAim.Applies:184", RuleLog.StatusSeconds,
                    "GrenadeAim.Applies: returns false because InventoryGui.IsVisible() || Menu.IsVisible() (line " +
                    "184)");
            }

            return false;
        }

        bool isGrenade = GrenadeSetup.IsGrenade(player.GetCurrentWeapon());
        if (RuleLog.Take("GrenadeAim.Applies:185", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeAim.Applies:185", RuleLog.StatusSeconds,
                $"GrenadeAim.Applies: returns {isGrenade} (line 185)");
        }

        return isGrenade;
    }

    private static bool IsLivingLocal(Player player)
    {
        bool living = player != null && player == Player.m_localPlayer && !player.IsDead();
        if (RuleLog.Take("GrenadeAim.IsLivingLocal", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeAim.IsLivingLocal", RuleLog.StatusSeconds,
                $"GrenadeAim.IsLivingLocal: returns {RuleLog.Shown(living)}");
        }

        return living;
    }

    // the landing spot dropped onto the ground below it, so the solver aims at the floor and not at the air
    private static Vector3 TargetPoint(Player player, AimSpot spot)
    {
        if (RuleLog.Take("GrenadeAim.TargetPoint", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeAim.TargetPoint", RuleLog.StatusSeconds,
                $"GrenadeAim.TargetPoint(player={RuleLog.Shown(player)}, spot={RuleLog.Shown(spot)})");
        }

        Vector3 dir = Quaternion.AngleAxis(spot.SideDegrees, Vector3.up) * _forward;
        Vector3 p = player.transform.position + dir * spot.Distance;
        RaycastHit hit;
        if (Physics.Raycast(p + Vector3.up * RayStartHeight, Vector3.down, out hit, RayLength,
                ThrowSolids.SolidsMask(),
                QueryTriggerInteraction.Ignore))
        {
            p.y = hit.point.y;
        }

        Vector3 targetPoint = p;
        if (RuleLog.Take("GrenadeAim.TargetPoint:196", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeAim.TargetPoint:196", RuleLog.StatusSeconds,
                $"GrenadeAim.TargetPoint: returns {targetPoint} (line 196)");
        }

        return targetPoint;
    }

    private static AimTuning Tuning()
    {
        var tuningResult = new AimTuning(ModSettings.GrenadeAimMetersPerUnit.Value,
            ModSettings.GrenadeAimDegreesPerUnit.Value,
            ModSettings.GrenadeAimMinDistance.Value, ModSettings.GrenadeAimMaxDistance.Value,
            ModSettings.GrenadeAimMaxSide.Value);
        if (RuleLog.Take("GrenadeAim.Tuning:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeAim.Tuning:3", RuleLog.StatusSeconds,
                $"GrenadeAim.Tuning: returns {RuleLog.Shown(tuningResult)}");
        }

        return tuningResult;
    }

    private static ArcVector ToArc(Vector3 v)
    {
        var toArcResult = new ArcVector(v.x, v.y, v.z);
        if (RuleLog.Take("GrenadeAim.ToArc:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeAim.ToArc:5", RuleLog.StatusSeconds,
                $"GrenadeAim.ToArc: returns {RuleLog.Shown(toArcResult)}");
        }

        return toArcResult;
    }
}
