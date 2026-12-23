// CannonBallFlight.cs - The flight of a fired Cannon Ball (D-053, D-054): a real ballistic ball, stepped like ...

using System;
using System.Collections.Generic;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Grenades.Domain;
using GunPowdered.Features.Skilling.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     The flight of a fired Cannon Ball (D-053, D-054): a real ballistic ball, stepped like the game's projectiles
///     (ThrowArcRules) and tested segment by segment against the world. It passes the FIRST tree or creature it meets
///     (damage, then speed and damage times the pass factor, and a new arc that lands half way between that impact and
///     the aimed spot); a second tree or creature stops it after the damage; rocks and buildings take its damage and
///     end the flight, bare terrain only ends it (D-055 addendum 1). Players and tamed animals are hit only by the
///     game's friendly-fire (PvP) rule, else the ball flies through them (D-055 addendum 2). Every impact shows a spark
///     burst; where the ball stops, a Cannon Ball item lies to be picked up again. Only the client that fired (the
///     owner of the network object) flies the ball; the others see it through the synced transform.
/// </summary>
internal sealed partial class CannonBallFlight : MonoBehaviour
{
    private const float BallRadius = 0.05f, RemoveDelay = 0.4f, TreeLogReach = 4f;
    private static readonly RaycastHit[] Hits = new RaycastHit[32];
    private static int _mask;

    /// <summary>The damage (pierce + blunt, before resistances) each hit of the last ball dealt, in order.</summary>
    internal static readonly List<float> LastDamages = new();

    private readonly List<string> _hits = new();
    private readonly HashSet<int> _passedRoots = new();
    private float _age, _target, _momentum = 1f, _speed;
    private string _ball = GunPowderedPrefabs.CannonBall;

    // D-157: the factor on the cannon's blunt part from the shooter's Cannons skill (1 until launched)
    private float _blunt = 1f;
    private bool _flying;
    private Transform _ignore;

    private bool _mobile;

    private ZNetView _nview;
    private int _passed;
    private Vector3? _passedTreeAt;
    private Vector3 _pos, _vel, _origin, _flatDir;
    private Character _shooter;

    /// <summary>What the last shot did (test hooks): "landed at 24.8 m (aimed 30.0 m), passed 1, stopped by Lox, hits:
    /// ...".</summary>
    internal static string LastReport { get; private set; } = "no shot yet";

    /// <summary>Where the last ball stopped (null while none has).</summary>
    internal static Vector3? LastStop { get; private set; }

    /// <summary>Flat distance of the last stop from where the ball left the muzzle.</summary>
    internal static float LastDistance { get; private set; }

    /// <summary>How many trees / creatures the last ball passed and how many it hit at all.</summary>
    internal static int LastPassed { get; private set; }

    internal static int LastHitCount { get; private set; }

    /// <summary>
    ///     The aimed flat distance of the last ball and where (flat, from the muzzle) it passed its tree / creature (0
    ///     = no pass).
    /// </summary>
    internal static float LastAimed { get; private set; }

    internal static float LastPassAt { get; private set; }

    /// <summary>A ball is in the air now.</summary>
    internal static bool InFlight { get; private set; }

    /// <summary>The ball prefab the last shot flew (test hooks).</summary>
    internal static string LastBall { get; private set; } = "";

    /// <summary>The last shot's damage before the momentum (cannon part + ball part, D-145; test hooks).</summary>
    internal static string LastShotDamage { get; private set; } = "";

    private void Awake()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonBallFlight.Awake - tick {System.Environment.TickCount}");
        }

        _nview = GetComponent<ZNetView>();
    }

    private void FixedUpdate()
    {
        try
        {
            if (!_flying || _nview == null || !_nview.IsValid() || !_nview.IsOwner())
            {
                if (RuleLog.Due("CannonBallFlight.FixedUpdate:110", RuleLog.StatusSeconds))
                {
                    ModLog.Every("CannonBallFlight.FixedUpdate:110", RuleLog.StatusSeconds,
                        "CannonBallFlight.FixedUpdate: returns because !_flying || _nview == null || " +
                            "!_nview.IsValid() || !_nview.IsOwner() (line 110)");
                }

                return;
            }

            float dt = Time.fixedDeltaTime;
            _age += dt;
            Vector3 from = _pos;
            ArcVector p = ToArc(_pos), v = ToArc(_vel);
            ThrowArcRules.Step(ref p, ref v, ModSettings.CannonGravity.Value, 0f, dt);
            _pos = ToVec(p);
            _vel = ToVec(v);
            if (RuleLog.Due("cannon-ball-flight", RuleLog.StatusSeconds))
            {
                ModLog.Every("cannon-ball-flight", RuleLog.StatusSeconds, "CannonBallFlight: ball at "
                    + _pos.ToString("0.0") + ", " +
                                                       Fmt(_vel.magnitude) + " m/s, "
                                                       + Fmt(Flat(_origin, _pos)) + " m out, passed " + _passed +
                                                       ", age " + Fmt(_age) + " s");
            }

            if (Segment(from, _pos))
            {
                if (RuleLog.Due("CannonBallFlight.FixedUpdate:120", RuleLog.StatusSeconds))
                {
                    ModLog.Every("CannonBallFlight.FixedUpdate:120", RuleLog.StatusSeconds,
                        $"CannonBallFlight.FixedUpdate: returns because Segment(from, _pos) (line 120) - " +
                            $"from={RuleLog.Shown(from)}, _pos={RuleLog.Shown(_pos)}");
                }

                return;
            }

            transform.position = _pos;
            if (_age >= ModSettings.CannonMaxFlightSeconds.Value)
            {
                Stop(_pos, "time ran out in the air");
            }
        }
        catch (NullReferenceException e)
        {
            ModLog.Warn(
                "CannonBallFlight.FixedUpdate: NullReferenceException - an object it used is not set or was taken " +
                    "away - " +
                e.GetType().Name + ": " + e.Message + " - the ball drops where it is" + "\n" + e.StackTrace);
            Stop(_pos, "error");
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn(
                "CannonBallFlight.FixedUpdate: MissingReferenceException - a destroyed Unity object was used - " +
                e.GetType().Name + ": " + e.Message + " - the ball drops where it is" + "\n" + e.StackTrace);
            Stop(_pos, "error");
        }
        catch (Exception e)
        {
            ModLog.Warn("CannonBallFlight.FixedUpdate: " + e.GetType().Name + ": " + e.Message +
                        " - the ball drops where it is" + "\n" + e.StackTrace);
            Stop(_pos, "error");
        }
    }

    /// <summary>Test only: forgets the last shot (a test that is about to fire must not read the shot of the test
    /// before).</summary>
    internal static void ClearLast()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonBallFlight.ClearLast - tick {System.Environment.TickCount}");
        }

        LastStop = null;
        LastReport = "not fired yet";
        LastDamages.Clear();
        LastPassed = 0;
        LastPassAt = 0f;
    }

    /// <summary>
    ///     Starts the flight from the muzzle (the object's position) with the launch velocity. targetFlat is the flat
    ///     distance of the aimed spot from the muzzle (for the landing rule). Expected outcome: true when the ball
    ///     flies (false without a valid network object).
    /// </summary>
    internal bool Launch(Character shooter, Transform ignoreRoot, Vector3 velocity, float targetFlat)
    {
        if (_nview == null || !_nview.IsValid())
        {
            if (RuleLog.Due("CannonBallFlight.Launch:82", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Launch:82", RuleLog.StatusSeconds,
                    $"CannonBallFlight.Launch: returns false because _nview == null || !_nview.IsValid() (line 82) - " +
                        $"shooter={RuleLog.Shown(shooter)}, ignoreRoot={RuleLog.Shown(ignoreRoot)}, " +
                        $"velocity={RuleLog.Shown(velocity)}, targetFlat={RuleLog.Shown(targetFlat)}, " +
                        $"_nview={RuleLog.Shown(_nview)}");
            }

            return false;
        }

        _shooter = shooter;
        // D-157: the shooter's Cannons skill makes the cannon's blunt part harder (x1.0 at level 0 .. x1.5 at level
        // 100); this runs on the shooter's client
        _blunt = SkillRules.CannonBluntFactor(GunSkills.Level(shooter, GunSkills.Cannons));
        GunSkills.Raise(shooter, GunSkills.Cannons, SkillRules.GainCannonShot);
        LastShotDamage = Damage().ToString();
        _ignore = ignoreRoot;
        _pos = _origin = transform.position;
        _vel = velocity;
        _speed = velocity.magnitude;
        var flat = new Vector3(velocity.x, 0f, velocity.z);
        _flatDir = flat.sqrMagnitude > 0f ? flat.normalized : Vector3.forward;
        _target = targetFlat;
        _flying = true;
        InFlight = true;
        LastStop = null;
        LastDamages.Clear();
        LastAimed = targetFlat;
        LastPassAt = 0f;
        LastReport = "in flight";
        ModLog.Verbose("CannonBallFlight: launched at " + Fmt(_speed) + " m/s towards " + Fmt(targetFlat) +
                       " m, from " + _origin.ToString("0.0"));
        return true;
    }

    // tests the step's segment against the world, nearest first; true when the ball stopped or turned (the step is
    // done)
    private bool Segment(Vector3 from, Vector3 to)
    {
        if (RuleLog.Due("CannonBallFlight.Segment", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Segment", RuleLog.StatusSeconds,
                $"CannonBallFlight.Segment(from={RuleLog.Shown(from)}, to={RuleLog.Shown(to)})");
        }

        Vector3 d = to - from;
        float len = d.magnitude;
        if (len <= 0f)
        {
            if (RuleLog.Due("CannonBallFlight.Segment:147", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Segment:147", RuleLog.StatusSeconds,
                    $"CannonBallFlight.Segment: returns false because len <= 0f (line 147) - " +
                        $"from={RuleLog.Shown(from)}, to={RuleLog.Shown(to)}");
            }

            return false;
        }

        int n = Physics.SphereCastNonAlloc(from, BallRadius, d / len, Hits, len, Mask(),
            QueryTriggerInteraction.Ignore);
        Array.Sort(Hits, 0, n, HitOrder.Instance);
        for (int i = 0; i < n; i++)
        {
            RaycastHit h = Hits[i];
            if (Ignored(h.collider))
            {
                if (RuleLog.Due("CannonBallFlight.Segment:153", RuleLog.StatusSeconds))
                {
                    ModLog.Every("CannonBallFlight.Segment:153", RuleLog.StatusSeconds,
                        "CannonBallFlight.Segment: skips to the next item (continue) because Ignored(h.collider) " +
                            "(line 153)");
                }

                continue;
            }

            Vector3 at = h.distance > 0f ? h.point : from;
            if (Impact(h.collider, at, h.normal.sqrMagnitude > 0f ? h.normal : -d / len))
            {
                if (RuleLog.Due("CannonBallFlight.Segment:155", RuleLog.StatusSeconds))
                {
                    ModLog.Every("CannonBallFlight.Segment:155", RuleLog.StatusSeconds,
                        $"CannonBallFlight.Segment: returns true because Impact(h.collider, at, " +
                            $"h.normal.sqrMagnitude > 0f ? h.normal : -d / len) (line 155) - " +
                            $"from={RuleLog.Shown(from)}, to={RuleLog.Shown(to)}");
                }

                return true;
            }
        }

        if (RuleLog.Due("CannonBallFlight.Segment:157", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Segment:157", RuleLog.StatusSeconds,
                $"CannonBallFlight.Segment: returns false (line 157) - from={RuleLog.Shown(from)}, " +
                    $"to={RuleLog.Shown(to)}");
        }

        return false;
    }

    private bool Ignored(Collider c)
    {
        if (RuleLog.Due("CannonBallFlight.Ignored", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Ignored", RuleLog.StatusSeconds,
                $"CannonBallFlight.Ignored(c={RuleLog.Shown(c)})");
        }

        if (c == null)
        {
            if (RuleLog.Due("CannonBallFlight.Ignored:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Ignored:1", RuleLog.StatusSeconds,
                    $"CannonBallFlight.Ignored: returns true because c == null - c={RuleLog.Shown(c)}");
            }

            return true;
        }

        Transform t = c.transform;
        if (_ignore != null && t.IsChildOf(_ignore))
        {
            if (RuleLog.Due("CannonBallFlight.Ignored:165", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Ignored:165", RuleLog.StatusSeconds,
                    "CannonBallFlight.Ignored: returns true because _ignore != null && t.IsChildOf(_ignore) (line " +
                        "165)");
            }

            return true;
        }

        if (_shooter != null && t.IsChildOf(_shooter.transform))
        {
            if (RuleLog.Due("CannonBallFlight.Ignored:166", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Ignored:166", RuleLog.StatusSeconds,
                    "CannonBallFlight.Ignored: returns true because _shooter != null && " +
                        "t.IsChildOf(_shooter.transform) (line 166)");
            }

            return true;
        }

        if (t.IsChildOf(transform))
        {
            if (RuleLog.Due("CannonBallFlight.Ignored:167", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Ignored:167", RuleLog.StatusSeconds,
                    $"CannonBallFlight.Ignored: returns true because t.IsChildOf(transform) (line 167) - " +
                        $"c={RuleLog.Shown(c)}, transform={RuleLog.Shown(transform)}");
            }

            return true;
        }

        Character ch = c.GetComponentInParent<Character>();
        if (ch != null && !HitsCreature(ch))
        {
            if (RuleLog.Due("CannonBallFlight.Ignored:169", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Ignored:169", RuleLog.StatusSeconds,
                    $"CannonBallFlight.Ignored: returns true because ch != null && !HitsCreature(ch) (line 169) - " +
                        $"c={RuleLog.Shown(c)}, ch={RuleLog.Shown(ch)}");
            }

            return true;
        } // a friend while PvP is off: the ball flies through (D-055 addendum 2)

        // a tree the ball breaks drops its logs right where it stood: they are still that tree, not a second target
        // (run cannonA)
        if (_passedTreeAt.HasValue && c.GetComponentInParent<TreeLog>() != null &&
            Flat(_passedTreeAt.Value, c.transform.position) < TreeLogReach)
        {
            if (RuleLog.Due("CannonBallFlight.Ignored:171", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Ignored:171", RuleLog.StatusSeconds,
                    $"CannonBallFlight.Ignored: returns true because _passedTreeAt.HasValue && " +
                        $"c.GetComponentInParent<TreeLog>() != null && Flat(_passedTreeAt.Value, " +
                        $"c.transform.position) < TreeLogReach (line 171) - c={RuleLog.Shown(c)}");
            }

            return true;
        }

        bool ignored = _passedRoots.Contains(RootId(c));
        if (RuleLog.Due("CannonBallFlight.Ignored:172", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Ignored:172", RuleLog.StatusSeconds,
                $"CannonBallFlight.Ignored: returns {ignored} (line 172)");
        }

        return ignored;
    }

    // the game's own friendly-fire rule for a player's projectile (Projectile.OnHit + Character.RPC_Damage, 1.0.21),
    // decided by CannonRules
    private bool HitsCreature(Character ch)
    {
        bool enemy = _shooter != null
            ? BaseAI.IsEnemy(_shooter, ch) ||
              (ch.GetBaseAI() != null && ch.GetBaseAI().IsAggravatable() && _shooter.IsPlayer())
            : !(ch.IsPlayer() || ch.IsTamed());
        var check = new HitCheck(enemy, _shooter != null && _shooter.IsPVPEnabled(), ch.IsPlayer(), ch.IsPVPEnabled());
        bool hits = CannonRules.HitsCreature(check);
        ModLog.Decision("cannon ball target", hits ? "hit" : "flies through", Utils.GetPrefabName(ch.gameObject.name) +
                                                                              " (" + check
                                                                              + ", tamed " + ch.IsTamed() + ")");
        bool hitsCreature = hits;
        if (RuleLog.Due("CannonBallFlight.HitsCreature:185", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.HitsCreature:185", RuleLog.StatusSeconds,
                $"CannonBallFlight.HitsCreature: returns {hitsCreature} (line 185)");
        }

        return hitsCreature;
    }

    // one impact; true when the step ends here (the ball stopped or flies on along a new arc)
    private bool Impact(Collider c, Vector3 at, Vector3 normal)
    {
        if (RuleLog.Due("CannonBallFlight.Impact", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Impact", RuleLog.StatusSeconds,
                $"CannonBallFlight.Impact(c={RuleLog.Shown(c)}, at={RuleLog.Shown(at)}, " +
                    $"normal={RuleLog.Shown(normal)})");
        }

        Character creature = c.GetComponentInParent<Character>();
        IDestructible tree = (IDestructible)c.GetComponentInParent<TreeBase>() ?? c.GetComponentInParent<TreeLog>();
        bool passable = creature != null || tree != null;
        IDestructible solid = passable ? null : SolidOf(c);
        ImpactOutcome outcome = CannonRules.OnImpact(KindOf(passable, solid), _passed);
        Spark(at, normal);
        if (outcome == ImpactOutcome.Stop)
        {
            Stop(at + normal * (BallRadius + 0.02f), "stopped by " + Name(c));
            if (RuleLog.Due("CannonBallFlight.Impact:201", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Impact:201", RuleLog.StatusSeconds,
                    $"CannonBallFlight.Impact: returns true (line 201) - c={RuleLog.Shown(c)}, " +
                        $"at={RuleLog.Shown(at)}, normal={RuleLog.Shown(normal)}");
            }

            return true;
        }

        float dealt = Damage(creature, tree, solid, c, at);
        _hits.Add(Name(c) + " " + Fmt(dealt));
        LastDamages.Add(dealt);
        if (outcome == ImpactOutcome.StopWithDamage)
        {
            Vector3 rest = solid != null ? at + normal * (BallRadius + 0.02f) : at;
            Stop(rest, "stopped by " + Name(c) + (solid != null ? " (building / rock, damaged)" : " (second target)"));
            if (RuleLog.Due("CannonBallFlight.Impact:210", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonBallFlight.Impact:210", RuleLog.StatusSeconds,
                    $"CannonBallFlight.Impact: returns true (line 210) - c={RuleLog.Shown(c)}, " +
                        $"at={RuleLog.Shown(at)}, normal={RuleLog.Shown(normal)}");
            }

            return true;
        }

        if (tree != null)
        {
            _passedTreeAt = at;
        }

        PassThrough(c, at);
        if (RuleLog.Due("CannonBallFlight.Impact:214", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonBallFlight.Impact:214", RuleLog.StatusSeconds,
                $"CannonBallFlight.Impact: returns true (line 214) - c={RuleLog.Shown(c)}, at={RuleLog.Shown(at)}, " +
                    $"normal={RuleLog.Shown(normal)}");
        }

        return true;
    }
}
