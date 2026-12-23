// CannonMount.More.cs - Cannon mount, second half (G04 split)

using System;
using System.Collections;
using System.Globalization;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Grenades.Domain;
using GunPowdered.Features.Skilling.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>Cannon mount, second half (G04 split).</summary>
internal partial class CannonMount
{
    private void GiveLoad(Player p)
    {
        if (RuleLog.Due("CannonMount.GiveLoad", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.GiveLoad", RuleLog.StatusSeconds, $"CannonMount.GiveLoad(p={RuleLog.Shown(p)})");
        }

        CannonInventory.Give(p, LoadedBall(), 1);
        CannonInventory.Give(p, GunPowderedPrefabs.Gunpowder, PowderPerShot());
    }

    private bool Load(Player p, CannonStatus s)
    {
        if (RuleLog.Due("CannonMount.Load", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Load", RuleLog.StatusSeconds,
                $"CannonMount.Load(p={RuleLog.Shown(p)}, s={RuleLog.Shown(s)})");
        }

        Inventory inv = p.GetInventory();
        string why = CannonStateRules.WhyNotLoad(s, CannonInventory.Count(inv, GunPowderedPrefabs.Gunpowder),
            PowderPerShot(),
            CannonAmmoRules.CountTaken(CannonAmmoRules.HandCannonMinTier, CannonInventory.BallsCarried(inv)));
        if (why != null)
        {
            bool tell = Tell(p, why);
            if (RuleLog.Due("CannonMount.Load:236", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Load:236", RuleLog.StatusSeconds,
                    $"CannonMount.Load: returns {tell} because why != null (line 236)");
            }

            return tell;
        }

        StartCoroutine(LoadAtMuzzle(p));
        if (RuleLog.Due("CannonMount.Load:238", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Load:238", RuleLog.StatusSeconds,
                $"CannonMount.Load: returns true (line 238) - p={RuleLog.Shown(p)}, s={RuleLog.Shown(s)}");
        }

        return true;
    }

    // D-053: 4 seconds at the muzzle with the cast ball in the player's hand; walking away or dying stops it, nothing
    // is used up then
    private IEnumerator LoadAtMuzzle(Player p)
    {
        Loading = true;
        float seconds =
                SkillRules.CannonLoadSeconds(ModSettings.CannonLoadSeconds.Value,
                    GunSkills.Level(p, GunSkills.Cannons)),
            end = Time.time + seconds,
            nextAnim = Time.time + AnimEvery;
        bool shown = ShowBallInHand(p, seconds,
            CannonAmmoRules.Choose(CannonAmmoRules.HandCannonMinTier, CannonInventory.BallsCarried(p.GetInventory())));
        ModLog.Verbose("CannonMount: loading for " + Fmt(seconds) + " s, ball in hand " + shown);
        while (Time.time < end)
        {
            if (p == null || p.IsDead() || !IsValid ||
                Vector3.Distance(p.transform.position, transform.position) > UseRange)
            {
                Loading = false;
                if (p != null)
                {
                    p.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_loading_stopped"));
                }

                ModLog.Verbose($"CannonMount: loading stopped (the player left) - p={RuleLog.Shown(p)}");
                yield break;
            }

            // user 2026-11-26: the moment the cannon is filled (another player, an earlier load) the fill animation
            // stops; none starts in the last AnimTail s
            CannonLoadStep step = CannonLoadRules.Step(Status().Loaded, Time.time, nextAnim, end, AnimTail);
            if (step == CannonLoadStep.StopFilled)
            {
                Loading = false;
                Tell(p, CannonStateRules.AlreadyLoaded);
                ModLog.Decision("hand cannon", "loading stopped",
                    "the cannon is already filled - no more fill animation");
                yield break;
            }

            if (step == CannonLoadStep.Animate)
            {
                p.GetZAnim().SetTrigger("interact");
                nextAnim += AnimEvery;
            }

            yield return null;
        }

        Loading = false;
        Inventory inv = p.GetInventory();
        string why = CannonStateRules.WhyNotLoad(Status(), CannonInventory.Count(inv, GunPowderedPrefabs.Gunpowder),
            PowderPerShot(),
            CannonAmmoRules.CountTaken(CannonAmmoRules.HandCannonMinTier, CannonInventory.BallsCarried(inv)));
        if (why != null)
        {
            Tell(p, why);
            if (RuleLog.Due("CannonMount.LoadAtMuzzle:268", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.LoadAtMuzzle:268", RuleLog.StatusSeconds,
                    $"CannonMount.LoadAtMuzzle: stops (yield break) because why != null (line 268) - " +
                        $"p={RuleLog.Shown(p)}, why={RuleLog.Shown(why)}");
            }

            yield break;
        }

        CannonInventory.Take(inv, GunPowderedPrefabs.Gunpowder, PowderPerShot());
        string ball = CannonAmmoRules.Choose(CannonAmmoRules.HandCannonMinTier, CannonInventory.BallsCarried(inv));
        CannonInventory.Take(inv, ball, 1);
        Claim();
        _nview.GetZDO().Set(KeyLoaded, true);
        _nview.GetZDO().Set(KeyBall, ball);
        _nview.GetZDO().Set(KeyFuse, 0L);
        ModLog.Verbose("CannonMount: loaded with " + ball);
        p.Message(MessageHud.MessageType.TopLeft, ItemCatalog.Cannon.Name + " loaded");
    }

    // the cast ball shows in the right hand for the loading time, for everybody (the game's own "use item" hand visual,
    // as for a feast)
    private static bool ShowBallInHand(Player p, float seconds, string ballPrefab)
    {
        GameObject ball = ObjectDB.instance != null
            ? ObjectDB.instance.GetItemPrefab(CannonAmmoRules.LoadedOrOld(ballPrefab))
            : null;
        if (UseHandVisual == null || ball == null)
        {
            if (RuleLog.Due("CannonMount.ShowBallInHand:284", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.ShowBallInHand:284", RuleLog.StatusSeconds,
                    "CannonMount.ShowBallInHand: returns false because UseHandVisual == null || ball == null (line " +
                        "284)");
            }

            return false;
        }

        try
        {
            UseHandVisual.Invoke(p, new object[] { ball, seconds });
            if (RuleLog.Due("CannonMount.ShowBallInHand:288", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.ShowBallInHand:288", RuleLog.StatusSeconds,
                    $"CannonMount.ShowBallInHand: returns true (line 288) - p={RuleLog.Shown(p)}, " +
                        $"seconds={RuleLog.Shown(seconds)}, ballPrefab={RuleLog.Shown(ballPrefab)}");
            }

            return true;
        }
        catch (NullReferenceException e)
        {
            ModLog.Warn(
                "CannonMount: the ball could not be shown in the hand: NullReferenceException - an object it used is " +
                    "not set or was taken away - " +
                (e.InnerException ?? e).Message + "\n" + e.StackTrace);
            return false;
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn(
                "CannonMount: the ball could not be shown in the hand: MissingReferenceException - a destroyed Unity " +
                    "object was used - " +
                (e.InnerException ?? e).Message + "\n" + e.StackTrace);
            return false;
        }
        catch (Exception e)
        {
            ModLog.Warn("CannonMount: the ball could not be shown in the hand: " + (e.InnerException ?? e).Message +
                        "\n" + e.StackTrace);
            return false;
        }
    }

    /// <summary>
    ///     Lights the fuse (the aiming player, torch in hand): the shot follows after the fuse seconds with the given
    ///     launch. Expected outcome: null when lit, else the reason.
    /// </summary>
    internal string Light(Player p, Vector3 velocity, float targetFlat)
    {
        string why = CannonStateRules.WhyNotLight(Status(), CannonInventory.HoldsTorch(p));
        if (why != null || _fireQueued)
        {
            string light = why ?? CannonStateRules.FuseBurning;
            if (RuleLog.Due("CannonMount.Light:314", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Light:314", RuleLog.StatusSeconds,
                    $"CannonMount.Light: returns {light} because why != null || _fireQueued (line 314)");
            }

            return light;
        }

        Claim();
        _nview.GetZDO().Set(KeyFuse, (long)(ZNet.instance.GetTimeSeconds() * 1000d));
        _fireQueued = true;
        StartCoroutine(FireAfterFuse(p, velocity, targetFlat));
        ModLog.Verbose("CannonMount: fuse lit, " + Fmt(ModSettings.CannonFuseSeconds.Value) + " s to the shot");
        return null;
    }

    // sparks and smoke out of the touch hole while the fuse burns, then the blast at the muzzle and the shot (D-052
    // addendum). The effects are networked vanilla ones: this client makes them, the others see them.
    private IEnumerator FireAfterFuse(Player p, Vector3 velocity, float targetFlat)
    {
        if (RuleLog.Due("CannonMount.FireAfterFuse", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.FireAfterFuse", RuleLog.StatusSeconds,
                $"CannonMount.FireAfterFuse(p={RuleLog.Shown(p)}, velocity={RuleLog.Shown(velocity)}, " +
                    $"targetFlat={RuleLog.Shown(targetFlat)})");
        }

        float end = Time.time + ModSettings.CannonFuseSeconds.Value;
        while (Time.time < end)
        {
            if (TouchHole != null)
            {
                CannonEffects.PlayFuse(TouchHole.position);
            }

            yield return new WaitForSeconds(Mathf.Min(FuseSparkEvery, Mathf.Max(0.01f, end - Time.time)));
        }

        _fireQueued = false;
        if (!IsValid || !Status().Loaded)
        {
            if (RuleLog.Due("CannonMount.FireAfterFuse:335", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.FireAfterFuse:335", RuleLog.StatusSeconds,
                    $"CannonMount.FireAfterFuse: stops (yield break) because !IsValid || !Status().Loaded (line 335) " +
                        $"- p={RuleLog.Shown(p)}, velocity={RuleLog.Shown(velocity)}, " +
                        $"targetFlat={RuleLog.Shown(targetFlat)}");
            }

            yield break;
        }

        if (Muzzle != null)
        {
            CannonEffects.PlayMuzzle(Muzzle.position, velocity);
        }

        Fire(p, velocity, targetFlat);
    }

    private void Fire(Player p, Vector3 velocity, float targetFlat)
    {
        Claim();
        string ball = LoadedBall();
        _nview.GetZDO().Set(KeyLoaded, false);
        GameObject flightPrefab = CannonSetup.ProjectileFor(ball);
        if (flightPrefab == null || Muzzle == null)
        {
            ModLog.Warn($"CannonMount: no ball flight prefab, the shot is lost - p={RuleLog.Shown(p)}, " +
                $"velocity={RuleLog.Shown(velocity)}, targetFlat={RuleLog.Shown(targetFlat)}");
            return;
        }

        GameObject shot = Instantiate(flightPrefab, Muzzle.position, Quaternion.LookRotation(velocity));
        CannonBallFlight flight = shot.GetComponent<CannonBallFlight>();
        if (flight != null)
        {
            flight.Arm(false, ball);
        }

        bool flies = flight != null && flight.Launch(p, transform, velocity, targetFlat);
        GunNoise.Alert(Muzzle.position, NoiseRules.CannonShotRadius, p, "hand cannon shot"); // D-149: mobs hear it
        if (p != null && ModSettings.CannonRecoil.Value > 0f)
        {
            p.ApplyPushback(-new Vector3(velocity.x, 0f, velocity.z).normalized, ModSettings.CannonRecoil.Value);
        }

        ModLog.Verbose("CannonMount: fired, ball flies " + flies + ", velocity " + velocity.ToString("0.0") +
                       ", aimed " + Fmt(targetFlat) + " m");
        if (CannonAim.Current == this)
        {
            CannonAim.End("fired");
        }
    }

    // broken or dismantled: the cannon (and its load) drop next to the stock's own wood and resin (D-052 addendum)
    private void OnDestroyed()
    {
        try
        {
            if (!IsValid)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"CannonMount.OnDestroyed: returns because !IsValid (line 362) - tick " +
                        $"{System.Environment.TickCount}");
                }

                return;
            }

            CannonStatus s = Status();
            Vector3 at = transform.position + Vector3.up * 0.5f;
            if (s.Mounted)
            {
                CannonInventory.Drop(GunPowderedPrefabs.Cannon, 1, at);
            }

            if (s.Mounted && s.Loaded)
            {
                CannonInventory.Drop(LoadedBall(), 1, at);
                CannonInventory.Drop(GunPowderedPrefabs.Gunpowder, PowderPerShot(), at);
            }

            ModLog.Verbose("CannonMount: stock destroyed, dropped cannon " + s.Mounted + ", load " +
                           (s.Mounted && s.Loaded));
        }
        catch (NullReferenceException e)
        {
            ModLog.Warn(
                "CannonMount.OnDestroyed: NullReferenceException - an object it used is not set or was taken away - " +
                e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("CannonMount.OnDestroyed: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("CannonMount.OnDestroyed: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
    }

    private void Claim()
    {
        if (RuleLog.Due("CannonMount.Claim", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Claim", RuleLog.StatusSeconds,
                $"CannonMount.Claim - tick {System.Environment.TickCount}");
        }

        if (!_nview.IsOwner())
        {
            _nview.ClaimOwnership();
        }
    }

    private static bool Tell(Player p, string why)
    {
        if (RuleLog.Due("CannonMount.Tell", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Tell", RuleLog.StatusSeconds,
                $"CannonMount.Tell(p={RuleLog.Shown(p)}, why={RuleLog.Shown(why)})");
        }

        p.Message(MessageHud.MessageType.Center, why);
        if (RuleLog.Due("CannonMount.Tell:397", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Tell:397", RuleLog.StatusSeconds,
                $"CannonMount.Tell: returns false (line 397) - p={RuleLog.Shown(p)}, why={RuleLog.Shown(why)}");
        }

        return false;
    }

    internal static int PowderPerShot()
    {
        int powderPerShotResult = Mathf.Max(1, Mathf.RoundToInt(ModSettings.CannonPowderPerShot.Value));
        if (RuleLog.Due("CannonMount.PowderPerShot:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.PowderPerShot:1", RuleLog.StatusSeconds,
                $"CannonMount.PowderPerShot: returns {RuleLog.Shown(powderPerShotResult)}");
        }

        return powderPerShotResult;
    }

    private static Transform Deep(Transform root, string name)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonMount.Deep(root={RuleLog.Shown(root)}, name={RuleLog.Shown(name)})");
        }

        if (root == null)
        {
            if (RuleLog.Due("CannonMount.Deep:3", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Deep:3", RuleLog.StatusSeconds,
                    $"CannonMount.Deep: returns null because root == null - root={RuleLog.Shown(root)}, " +
                        $"name={RuleLog.Shown(name)}");
            }

            return null;
        }

        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name)
            {
                Transform deep = t;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"CannonMount.Deep: returns {deep} because t.name == name (line 406)");
                }

                return deep;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonMount.Deep: returns null (line 407) - root={RuleLog.Shown(root)}, " +
                $"name={RuleLog.Shown(name)}");
        }

        return null;
    }

    private static ArcVector ToArc(Vector3 v)
    {
        ArcVector toArcResult = new ArcVector(v.x, v.y, v.z);
        if (RuleLog.Due("CannonMount.ToArc:4", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.ToArc:4", RuleLog.StatusSeconds,
                $"CannonMount.ToArc: returns {RuleLog.Shown(toArcResult)}");
        }

        return toArcResult;
    }

    private static string Fmt(float f)
    {
        string fmtResult = f.ToString("0.0", CultureInfo.InvariantCulture);
        if (RuleLog.Due("CannonMount.Fmt:6", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Fmt:6", RuleLog.StatusSeconds,
                $"CannonMount.Fmt: returns {RuleLog.Shown(fmtResult)}");
        }

        return fmtResult;
    }
}
