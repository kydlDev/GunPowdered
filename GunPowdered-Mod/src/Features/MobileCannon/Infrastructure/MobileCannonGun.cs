// MobileCannonGun.cs - Loading and firing one Mobile Cannon (D-045, D-104). At the muzzle the player loads ...

using System;
using System.Collections;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Cannon.Infrastructure;
using GunPowdered.Features.MobileCannon.Domain;
using GunPowdered.Features.Skilling.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     Loading and firing one Mobile Cannon (D-045, D-104). At the muzzle the player loads gunpowder and one Flametal
///     Cannon Ball or better (D-145) (a few seconds, staying close); with a torch in hand on the touch hole the fuse
///     burns (sparks), then the ball leaves the barrel the way the crank set it and the carriage rolls back. The load
///     and the fuse live in the piece's ZDO, so a loaded cannon stays loaded after a relog. The ball's flight is the
///     Hand Cannon's (CannonBallFlight, D-055 / D-057); its damage is the Mobile Cannon's part plus the ball's (D-145).
/// </summary>
internal sealed class MobileCannonGun : MonoBehaviour
{
    private const double MillisecondsPerSecond = 1000d;
    private const float ShortestWait = 0.01f;

    internal const string
        KeyLoaded = "gp_mc_loaded", KeyFuse = "gp_mc_fuse", KeyBall = "gp_mc_ball"; // D-145: which ball is loaded

    private const string Barrel = "cannon_barrel", MuzzleName = "Muzzle", TouchHoleName = "TouchHole";
    private const float UseRange = 3.5f, AnimEvery = 1.2f, AnimTail = 0.9f, SparkEvery = 0.12f;
    private Transform _barrel;
    private Rigidbody _body;

    private ZNetView _nview;

    internal bool Loaded => IsValid && _nview.GetZDO().GetBool(KeyLoaded);

    /// <summary>The ball in the barrel (D-145; a cannon loaded before D-145 holds an Iron Cannon Ball).</summary>
    internal string LoadedBall => CannonAmmoRules.LoadedOrOld(IsValid ? _nview.GetZDO().GetString(KeyBall) : "");

    internal bool Lit { get; private set; }

    internal bool Loading { get; private set; }

    /// <summary>"loading...", "fuse burning!", "loaded" or "empty".</summary>
    internal string StateText
    {
        get
        {
            if (Loading)
            {
                return "loading...";
            }

            if (Lit)
            {
                return "fuse burning!";
            }

            return Loaded ? "loaded" : "empty";
        }
    }

    internal bool IsValid => _nview != null && _nview.IsValid();

    internal Transform MuzzlePoint { get; private set; }

    internal Transform TouchHolePoint { get; private set; }

    private void Awake()
    {
        _nview = GetComponent<ZNetView>();
        _body = GetComponent<Rigidbody>();
        Transform model = transform.Find(MobileCannonSetup.ModelName);
        _barrel = model != null ? model.Find(Barrel) : null;
        if (_barrel != null && model != null)
        {
            // the muzzle and touch hole are empties of the model; they ride on the barrel so they follow the crank
            MuzzlePoint = Point(model.Find(MuzzleName), "gp_muzzle");
            TouchHolePoint = Point(model.Find(TouchHoleName), "gp_touchhole");
            // D-182: the muzzle keeps its small box - a 0.7 m solid box is part of the cart's body and tipped its nose
            // down (a19play1 mobilecannon-fire: the ball landed 2 m away); looking anywhere on the cannon but its
            // handle loads it instead (MobileCannonUsePatch)
            Handle<MobileCannonMuzzle>(MuzzlePoint, new Vector3(0.3f, 0.3f, 0.35f));
            Handle<MobileCannonTouchHole>(TouchHolePoint, new Vector3(0.2f, 0.2f, 0.2f));
        }

        WearNTear wnt = GetComponent<WearNTear>();
        if (wnt != null)
        {
            wnt.m_onDestroyed = (Action)Delegate.Combine(wnt.m_onDestroyed, new Action(OnDestroyed));
        }

        ModLog.Verbose("MobileCannonGun: " + name + " barrel " + (_barrel != null) + ", muzzle " +
                       (MuzzlePoint != null) + ", touch hole " + (TouchHolePoint != null) + ", loaded " + Loaded);
    }

    /// <summary>D-182: what the player sees looking at the muzzle - or anywhere on the cannon but its handle.</summary>
    internal string LoadHoverText()
    {
        string loadHoverTextResult = Localization.instance.Localize("Mobile Cannon (" + StateText + ")"
                                              + (CannonLoadRules.OffersLoad(Loaded, Lit, Loading)
                                                  ? "\n[<color=yellow><b>$KEY_Use</b></color>] Load gunpowder and a " +
                                                      "Flametal Cannon Ball"
                                                  : ""));
        if (RuleLog.Due("MobileCannonGun.LoadHoverText:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonGun.LoadHoverText:1", RuleLog.StatusSeconds,
                $"MobileCannonGun.LoadHoverText: returns {RuleLog.Shown(loadHoverTextResult)}");
        }

        return loadHoverTextResult;
        // no refill prompt until it is empty (user 2026-11-26)
    }

    private Transform Point(Transform empty, string name)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonGun.Point(empty={RuleLog.Shown(empty)}, name={RuleLog.Shown(name)})");
        }

        if (empty == null)
        {
            if (RuleLog.Due("MobileCannonGun.Point:3", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonGun.Point:3", RuleLog.StatusSeconds,
                    $"MobileCannonGun.Point: returns null because empty == null - empty={RuleLog.Shown(empty)}, " +
                        $"name={RuleLog.Shown(name)}");
            }

            return null;
        }

        var go = new GameObject(name);
        go.transform.SetParent(_barrel, false);
        go.transform.position = empty.position;
        go.transform.rotation = _barrel.rotation;
        Transform point = go.transform;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonGun.Point: returns {point} (line 72)");
        }

        return point;
    }

    private void Handle<T>(Transform at, Vector3 size) where T : MobileCannonPart
    {
        if (RuleLog.Due("MobileCannonGun.Handle", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonGun.Handle", RuleLog.StatusSeconds,
                $"MobileCannonGun.Handle(at={RuleLog.Shown(at)}, size={RuleLog.Shown(size)})");
        }

        if (at == null)
        {
            if (RuleLog.Due("MobileCannonGun.Handle:4", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonGun.Handle:4", RuleLog.StatusSeconds,
                    $"MobileCannonGun.Handle: returns because at == null - at={RuleLog.Shown(at)}, " +
                        $"size={RuleLog.Shown(size)}");
            }

            return;
        }

        at.gameObject.layer = gameObject.layer;
        BoxCollider box = at.gameObject.AddComponent<BoxCollider>();
        box.size = size;
        at.gameObject.AddComponent<T>().Gun = this;
    }

    /// <summary>
    ///     Starts loading at the muzzle. Expected outcome: true when the loading started (false with the reason shown
    ///     to the player).
    /// </summary>
    internal bool Load(Player p)
    {
        if (RuleLog.Due("MobileCannonGun.Load", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonGun.Load", RuleLog.StatusSeconds, $"MobileCannonGun.Load(p={RuleLog.Shown(p)})");
        }

        if (p == null || !IsValid)
        {
            if (RuleLog.Due("MobileCannonGun.Load:5", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonGun.Load:5", RuleLog.StatusSeconds,
                    $"MobileCannonGun.Load: returns false because p == null || !IsValid - p={RuleLog.Shown(p)}");
            }

            return false;
        }

        if (Loading)
        {
            bool tell = Tell(p, "Already loading");
            if (RuleLog.Due("MobileCannonGun.Load:90", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonGun.Load:90", RuleLog.StatusSeconds,
                    $"MobileCannonGun.Load: returns {tell} because _loading (line 90)");
            }

            return tell;
        }

        Inventory inv = p.GetInventory();
        string why = MobileCannonFireRules.WhyNotLoad(Loaded, CannonInventory.Count(inv, GunPowderedPrefabs.Gunpowder),
            Powder(),
            CannonAmmoRules.CountTaken(CannonAmmoRules.MobileCannonMinTier, CannonInventory.BallsCarried(inv)));
        if (why != null)
        {
            bool loadResult = Tell(p, why);
            if (RuleLog.Due("MobileCannonGun.Load:93", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonGun.Load:93", RuleLog.StatusSeconds,
                    $"MobileCannonGun.Load: returns {loadResult} because why != null (line 93)");
            }

            return loadResult;
        }

        StartCoroutine(LoadAtMuzzle(p));
        if (RuleLog.Due("MobileCannonGun.Load:95", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonGun.Load:95", RuleLog.StatusSeconds,
                $"MobileCannonGun.Load: returns true (line 95) - p={RuleLog.Shown(p)}");
        }

        return true;
    }

    private IEnumerator LoadAtMuzzle(Player p)
    {
        Loading = true;
        float seconds = SkillRules.CannonLoadSeconds(ModSettings.MobileCannonLoadSeconds.Value,
            GunSkills.Level(p, GunSkills.Cannons));
        float end = Time.time + seconds;
        float nextAnim = Time.time;
        bool goesOn = true;
        ModLog.Verbose("MobileCannonGun: loading for " + seconds.ToString("0.0") + " s");
        while (goesOn && Time.time < end)
        {
            goesOn = LoadFrame(p, end, ref nextAnim);
            if (goesOn)
            {
                yield return null;
            }
        }

        Loading = false;
        if (goesOn)
        {
            Fill(p);
        }
    }

    /// <summary>
    ///     One frame at the muzzle; false stops the loading. User 2026-11-26: the moment the cannon is filled (another
    ///     player, an earlier load) the fill animation stops; none starts in the last AnimTail s.
    /// </summary>
    private bool LoadFrame(Player p, float end, ref float nextAnim)
    {
        bool there = p != null && IsAtMuzzle(p);
        CannonLoadStep step = CannonLoadRules.Step(there && Loaded, Time.time, nextAnim, end, AnimTail);
        bool goesOn = there && step != CannonLoadStep.StopFilled;
        if (!there && p != null)
        {
            p.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_loading_stopped"));
        }
        else if (there && !goesOn)
        {
            Tell(p, MobileCannonFireRules.AlreadyLoaded);
        }
        else if (goesOn && step == CannonLoadStep.Animate)
        {
            p.GetZAnim().SetTrigger("interact");
            nextAnim += AnimEvery;
        }
        else
        {
            // nothing to show this frame
        }

        if (!goesOn)
        {
            ModLog.Decision("mobile cannon", "loading stopped",
                there ? "the cannon is already filled - no more fill animation" : "the player left");
        }

        if (RuleLog.Due("MobileCannonGun.LoadFrame", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonGun.LoadFrame", RuleLog.StatusSeconds,
                $"MobileCannonGun.LoadFrame: player at the muzzle {there}, step {step}, returns {goesOn}");
        }

        return goesOn;
    }

    private bool IsAtMuzzle(Player p)
    {
        bool there = !p.IsDead() && IsValid && MuzzlePoint != null &&
                     Vector3.Distance(p.transform.position, MuzzlePoint.position) <= UseRange;
        if (RuleLog.Due("MobileCannonGun.IsAtMuzzle", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonGun.IsAtMuzzle", RuleLog.StatusSeconds,
                $"MobileCannonGun.IsAtMuzzle: {p.GetPlayerName()}, returns {there}");
        }

        return there;
    }

    private void Fill(Player p)
    {
        Inventory inv = p.GetInventory();
        string why = MobileCannonFireRules.WhyNotLoad(Loaded, CannonInventory.Count(inv, GunPowderedPrefabs.Gunpowder),
            Powder(),
            CannonAmmoRules.CountTaken(CannonAmmoRules.MobileCannonMinTier, CannonInventory.BallsCarried(inv)));
        if (why == null)
        {
            CannonInventory.Take(inv, GunPowderedPrefabs.Gunpowder, Powder());
            string ball = CannonAmmoRules.Choose(CannonAmmoRules.MobileCannonMinTier,
                CannonInventory.BallsCarried(inv));
            CannonInventory.Take(inv, ball, 1);
            Claim();
            _nview.GetZDO().Set(KeyLoaded, true);
            _nview.GetZDO().Set(KeyBall, ball);
            _nview.GetZDO().Set(KeyFuse, 0L);
            p.Message(MessageHud.MessageType.TopLeft, Loc.T("gunpowdered_msg_cannon_loaded"));
        }
        else
        {
            Tell(p, why);
        }

        ModLog.Decision("mobile cannon", why == null ? "loaded" : "not loaded",
            $"{Powder()} gunpowder + 1 ball - {why ?? "done"}");
    }

    /// <summary>
    ///     Lights the fuse with the torch in the player's hand. Expected outcome: null when lit, else the reason (also
    ///     shown to the player).
    /// </summary>
    internal string Light(Player p)
    {
        if (p == null || !IsValid)
        {
            if (RuleLog.Due("MobileCannonGun.Light:137", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonGun.Light:137", RuleLog.StatusSeconds,
                    $"MobileCannonGun.Light: returns \"no cannon\" because p == null || !IsValid (line 137) - " +
                        $"p={RuleLog.Shown(p)}");
            }

            return "no cannon";
        }

        string why = MobileCannonFireRules.WhyNotLight(Loaded, Lit, CannonInventory.HoldsTorch(p));
        if (why != null)
        {
            Tell(p, why);
            string light = why;
            if (RuleLog.Due("MobileCannonGun.Light:139", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonGun.Light:139", RuleLog.StatusSeconds,
                    $"MobileCannonGun.Light: returns {light} because why != null (line 139)");
            }

            return light;
        }

        Claim();
        _nview.GetZDO().Set(KeyFuse, (long)(ZNet.instance.GetTimeSeconds() * MillisecondsPerSecond));
        Lit = true;
        StartCoroutine(FireAfterFuse(p));
        ModLog.Decision("mobile cannon", "fuse lit",
            ModSettings.MobileCannonFuseSeconds.Value.ToString("0.0") + " s to the shot");
        return null;
    }

    private IEnumerator FireAfterFuse(Player p)
    {
        if (RuleLog.Due("MobileCannonGun.FireAfterFuse", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonGun.FireAfterFuse", RuleLog.StatusSeconds,
                $"MobileCannonGun.FireAfterFuse(p={RuleLog.Shown(p)})");
        }

        float end = Time.time + ModSettings.MobileCannonFuseSeconds.Value;
        while (Time.time < end)
        {
            if (TouchHolePoint != null)
            {
                CannonEffects.PlayFuse(TouchHolePoint.position);
            }

            yield return new WaitForSeconds(Mathf.Min(SparkEvery, Mathf.Max(ShortestWait, end - Time.time)));
        }

        Lit = false;
        if (!IsValid || !Loaded)
        {
            if (RuleLog.Due("MobileCannonGun.FireAfterFuse:158", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonGun.FireAfterFuse:158", RuleLog.StatusSeconds,
                    $"MobileCannonGun.FireAfterFuse: stops (yield break) because !IsValid || !Loaded (line 158) - " +
                        $"p={RuleLog.Shown(p)}");
            }

            yield break;
        }

        Fire(p);
    }

    private void Fire(Player p)
    {
        Claim();
        string ball = LoadedBall;
        _nview.GetZDO().Set(KeyLoaded, false);
        GameObject prefab = CannonSetup.ProjectileFor(ball);
        if (prefab == null || MuzzlePoint == null || _barrel == null)
        {
            ModLog.Warn($"MobileCannonGun: no ball flight prefab or muzzle, the shot is lost - p={RuleLog.Shown(p)}");
            return;
        }

        Vector3 dir = _barrel.forward;
        float speed = ModSettings.MobileCannonMuzzleSpeed.Value;
        float pitch = Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
        float range = MobileCannonFireRules.Range(speed, pitch, ModSettings.CannonGravity.Value);
        Vector3 velocity = dir * speed;
        CannonEffects.PlayMuzzle(MuzzlePoint.position, velocity);
        GunNoise.Alert(MuzzlePoint.position, NoiseRules.MobileCannonShotRadius, p, "mobile cannon shot"); // D-149
        GameObject shot = Instantiate(prefab, MuzzlePoint.position + dir * 0.1f, Quaternion.LookRotation(velocity));
        CannonBallFlight flight = shot.GetComponent<CannonBallFlight>();
        if (flight != null)
        {
            flight.Arm(true, ball);
        }

        bool flies = flight != null && flight.Launch(p, transform, velocity, range);
        float recoil = ModSettings.MobileCannonRecoil.Value;
        if (_body != null && recoil > 0f)
        {
            _body.AddForce(-new Vector3(dir.x, 0f, dir.z).normalized * recoil, ForceMode.VelocityChange);
        }

        ModLog.Decision("mobile cannon", "fired",
            "ball flies " + flies + ", " + speed.ToString("0") + " m/s at " + pitch.ToString("0.0") +
            " deg, expected range " + range.ToString("0") + " m, recoil " + recoil.ToString("0.0") + " m/s");
    }

    // broken or dismantled while loaded: the load drops next to the wreck
    private void OnDestroyed()
    {
        try
        {
            if (!IsValid || !Loaded)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"MobileCannonGun.OnDestroyed: returns because !IsValid || !Loaded (line 190) - " +
                        $"tick {System.Environment.TickCount}");
                }

                return;
            }

            Vector3 at = transform.position + Vector3.up * 0.6f;
            CannonInventory.Drop(LoadedBall, 1, at);
            CannonInventory.Drop(GunPowderedPrefabs.Gunpowder, Powder(), at);
            ModLog.Verbose($"MobileCannonGun: destroyed while loaded - the load dropped - tick " +
                $"{System.Environment.TickCount}");
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("MobileCannonGun.OnDestroyed: a destroyed Unity object was used - " + e.Message + "\n"
                + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("MobileCannonGun.OnDestroyed: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
    }

    private void Claim()
    {
        if (RuleLog.Due("MobileCannonGun.Claim", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonGun.Claim", RuleLog.StatusSeconds,
                $"MobileCannonGun.Claim - tick {System.Environment.TickCount}");
        }

        if (!_nview.IsOwner())
        {
            _nview.ClaimOwnership();
        }
    }

    private static bool Tell(Player p, string why)
    {
        if (RuleLog.Due("MobileCannonGun.Tell", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonGun.Tell", RuleLog.StatusSeconds,
                $"MobileCannonGun.Tell(p={RuleLog.Shown(p)}, why={RuleLog.Shown(why)})");
        }

        p.Message(MessageHud.MessageType.Center, why);
        if (RuleLog.Due("MobileCannonGun.Tell:212", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonGun.Tell:212", RuleLog.StatusSeconds,
                $"MobileCannonGun.Tell: returns false (line 212) - p={RuleLog.Shown(p)}, why={RuleLog.Shown(why)}");
        }

        return false;
    }

    private static int Powder()
    {
        int powderResult = Mathf.Max(1, ModSettings.MobileCannonPowderPerShot.Value);
        if (RuleLog.Due("MobileCannonGun.Powder:6", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonGun.Powder:6", RuleLog.StatusSeconds,
                $"MobileCannonGun.Powder: returns {RuleLog.Shown(powderResult)}");
        }

        return powderResult;
    }
}
