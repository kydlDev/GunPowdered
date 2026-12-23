// CannonTestHooks.cs - TestLab hooks for the mounted Hand Cannon (D-051 .. D-054). The player acts through ...

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Cannon.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     TestLab hooks for the mounted Hand Cannon (D-051 .. D-054). The player acts through the stock's own Interact
///     (mount, load, aim, take off) and the game's attack (StartAttack, which the CannonAttackPatch turns into lighting
///     the fuse), so the real paths run; only the aimed spot is fixed (a distance and side angle instead of the
///     camera). Targets put on the shot line stand still (their AI is switched off and they are tracked).
/// </summary>
internal static partial class CannonTestHooks
{
    private const float DropMetres = 1.5f;

    private static CannonMount _stock;
    private static Vector3 _stockAt;
    private static int _fuse0, _muzzle0, _impact0;
    private static readonly List<GameObject> Placed = new();

    /// Places a Cannon Stock dz metres in front of the player, facing the way the player faces. Returns "stock at (x,
    /// z)".
    [TestHook("GunPowdered.cannonSpawnStock")]
    private static string SpawnStock(double dz)
    {
        Player p = Player.m_localPlayer;
        GameObject prefab = ZNetScene.instance != null
            ? ZNetScene.instance.GetPrefab(GunPowderedPrefabs.CannonStock)
            : null;
        if (p == null || prefab == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CannonTestHooks.SpawnStock: returns \"no player or no stock prefab\" because p == null || " +
                        "prefab == null (line 30)");
            }

            return "no player or no stock prefab";
        }

        RemoveStock();
        Vector3 fwd = p.transform.forward;
        fwd.y = 0f;
        fwd.Normalize();
        Vector3 at = p.transform.position + fwd * (float)dz;
        at.y = Ground(at);
        GameObject go = Object.Instantiate(prefab, at, Quaternion.LookRotation(fwd));
        _stock = go.GetComponent<CannonMount>();
        // built by this player, as with the hammer (a piece nobody placed gives back only a third of its resources, run
        // cannonB)
        Piece piece = go.GetComponent<Piece>();
        ZNetView pnv = go.GetComponent<ZNetView>();
        if (piece != null && pnv != null && pnv.IsValid())
        {
            pnv.GetZDO().Set(ZDOVars.s_creator, p.GetPlayerID());
            AccessTools.Field(typeof(Piece), "m_creator").SetValue(piece, p.GetPlayerID());
        }

        _stockAt = at;
        _fuse0 = CannonEffects.FuseCount;
        _muzzle0 = CannonEffects.MuzzleCount;
        _impact0 = CannonEffects.ImpactCount;
        CannonAim.TestAim = null;
        ModLog.Verbose("CannonTestHooks: stock placed at " + at.ToString("0.0") + ", behaviour " + (_stock != null));
        return _stock != null ? "stock at (" + F(at.x) + ", " + F(at.z) + ")" : "stock without CannonMount";
    }

    /// Takes the Cannon Stock nearest to the player (placed by the lab's spawn step) as the stock the other hooks use.
    /// Returns "adopted at N m".
    [TestHook("GunPowdered.cannonAdoptStock")]
    private static string AdoptStock()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CannonTestHooks.AdoptStock()");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("CannonTestHooks.AdoptStock: returns \"no player\" because p == null (line 62)");
            }

            return "no player";
        }

        CannonMount best = null;
        float bestDist = 30f;
        foreach (CannonMount m in Object.FindObjectsByType<CannonMount>(FindObjectsSortMode.None))
        {
            float d = Vector3.Distance(p.transform.position, m.transform.position);
            if (d < bestDist)
            {
                best = m;
                bestDist = d;
            }
        }

        if (best == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CannonTestHooks.AdoptStock: returns \"no stock within 30 m\" because best == null (line 70)");
            }

            return "no stock within 30 m";
        }

        _stock = best;
        _stockAt = best.transform.position;
        _fuse0 = CannonEffects.FuseCount;
        _muzzle0 = CannonEffects.MuzzleCount;
        _impact0 = CannonEffects.ImpactCount;
        string adoptStock = "adopted at " + F(bestDist) + " m";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.AdoptStock: returns {adoptStock} (line 76)");
        }

        return adoptStock;
    }

    /// The player interacts with the stock (alt = shift + use). Returns what Interact answered.
    [TestHook("GunPowdered.cannonUse")]
    private static bool Use(bool alt)
    {
        Player p = Player.m_localPlayer;
        if (p == null || _stock == null)
        {
            if (RuleLog.Due("CannonTestHooks.Use:84", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonTestHooks.Use:84", RuleLog.StatusSeconds,
                    "CannonTestHooks.Use: returns false because p == null || _stock == null (line 84)");
            }

            return false;
        }

        bool r = _stock.Interact(p, false, alt);
        ModLog.Verbose("CannonTestHooks: use (alt " + alt + ") -> " + r + ", hover now: " +
                       _stock.GetHoverText().Replace("\n", " | "));
        return r;
    }

    /// "mounted X, loaded Y, barrel shown Z, loading W, aiming V".
    [TestHook("GunPowdered.cannonState")]
    private static string State()
    {
        if (RuleLog.Due("CannonTestHooks.State", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonTestHooks.State", RuleLog.StatusSeconds, "CannonTestHooks.State()");
        }

        if (_stock == null)
        {
            return "no stock";
        }

        CannonStatus s = _stock.Status();
        bool barrel = _stock.Barrel != null && _stock.Barrel.gameObject.activeSelf;
        string stateResult = "mounted " + s.Mounted + ", loaded " + s.Loaded + ", barrel shown " + barrel +
                             ", loading " + _stock.Loading + ", aiming " + (CannonAim.Current == _stock);
        if (RuleLog.Due("CannonTestHooks.State:98", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonTestHooks.State:98", RuleLog.StatusSeconds,
                $"CannonTestHooks.State: returns {stateResult} (line 98)");
        }

        return stateResult;
    }

    /// Is the cast ball in the player's right hand right now (the game's own hand visual, as everybody sees it)?
    [TestHook("GunPowdered.cannonBallInHand")]
    private static bool BallInHand()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CannonTestHooks.BallInHand()");
        }

        Player p = Player.m_localPlayer;
        ZNetView nv = p != null ? p.GetComponent<ZNetView>() : null;
        bool ballInHand = nv != null && nv.IsValid() && nv.GetZDO().GetInt(ZDOVars.s_rightItem) ==
            GunPowderedPrefabs.CannonBall.GetStableHashCode();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.BallInHand: returns {ballInHand} (line 108)");
        }

        return ballInHand;
    }

    /// Starts aiming (Interact) at a spot distance metres out and side degrees off the stock's forward. Returns "aiming
    /// True at D m".
    [TestHook("GunPowdered.cannonAim")]
    private static string Aim(double distance, double side)
    {
        if (RuleLog.Due("CannonTestHooks.Aim", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonTestHooks.Aim", RuleLog.StatusSeconds,
                $"CannonTestHooks.Aim(distance={distance}, side={side})");
        }

        Player p = Player.m_localPlayer;
        if (p == null || _stock == null)
        {
            if (RuleLog.Due("CannonTestHooks.Aim:117", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonTestHooks.Aim:117", RuleLog.StatusSeconds,
                    "CannonTestHooks.Aim: returns \"no stock\" because p == null || _stock == null (line 117)");
            }

            return "no stock";
        }

        CannonAim.TestAim = new Vector2((float)distance, (float)side);
        if (CannonAim.Current != _stock)
        {
            _stock.Interact(p, false, false);
        }

        string aimResult = "aiming " + (CannonAim.Current == _stock) + " at " + F(CannonAim.TargetDistance) + " m";
        if (RuleLog.Due("CannonTestHooks.Aim:120", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonTestHooks.Aim:120", RuleLog.StatusSeconds,
                $"CannonTestHooks.Aim: returns {aimResult} (line 120)");
        }

        return aimResult;
    }

    /// Presses attack the way the game does (Humanoid.StartAttack). Returns the cannon's answer: "lit" or why not.
    [TestHook("GunPowdered.cannonLight")]
    private static string Light()
    {
        if (RuleLog.Due("CannonTestHooks.Light", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonTestHooks.Light", RuleLog.StatusSeconds, "CannonTestHooks.Light()");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.Due("CannonTestHooks.Light:129", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonTestHooks.Light:129", RuleLog.StatusSeconds,
                    "CannonTestHooks.Light: returns \"no player\" because p == null (line 129)");
            }

            return "no player";
        }

        CannonBallFlight.ClearLast();
        p.StartAttack(null, false);
        string light = CannonAim.LastLight;
        if (RuleLog.Due("CannonTestHooks.Light:132", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonTestHooks.Light:132", RuleLog.StatusSeconds,
                $"CannonTestHooks.Light: returns {light} (line 132)");
        }

        return light;
    }

    /// What the last shot did ("landed at ... m (aimed ... m), passed N, stopped by ..., hits: ...").
    [TestHook("GunPowdered.cannonShot")]
    private static string Shot()
    {
        return CannonBallFlight.LastReport;
    }

    /// Has the last fired ball come to rest?
    [TestHook("GunPowdered.cannonShotDone")]
    private static bool ShotDone()
    {
        return !CannonBallFlight.InFlight && CannonBallFlight.LastStop.HasValue;
    }

    /// Did the last ball stop within tolerance metres of distance (flat, from the muzzle)?
    [TestHook("GunPowdered.cannonLandedNear")]
    private static bool LandedNear(double distance, double tolerance)
    {
        bool ok = ShotDone() && Mathf.Abs(CannonBallFlight.LastDistance - (float)distance) <= (float)tolerance;
        ModLog.Verbose("CannonTestHooks: landed " + F(CannonBallFlight.LastDistance) + " m, wanted " +
                       F((float)distance) + " +- " + F((float)tolerance) + " -> " + ok);
        return ok;
    }

    /// Did the last ball land where the landing rule says after its pass-through (D-053 addendum 2), within tolerance?
    /// "held, expected X, landed Y" or "broken, ...".
    [TestHook("GunPowdered.cannonLandingRule")]
    private static string LandingRule(double tolerance)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.LandingRule(tolerance={tolerance})");
        }

        if (!ShotDone() || CannonBallFlight.LastPassed < 1)
        {
            return "no pass-through shot";
        }

        float want = CannonRules.PassThroughLanding(CannonBallFlight.LastAimed, CannonBallFlight.LastPassAt);
        bool ok = Mathf.Abs(CannonBallFlight.LastDistance - want) <= (float)tolerance;
        string landingRule = (ok ? "held" : "broken") + ", expected " + F(want) + ", landed " +
                             F(CannonBallFlight.LastDistance);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.LandingRule: returns {landingRule} (line 160)");
        }

        return landingRule;
    }

    /// The damage of each hit of the last ball, in order: "130.0, 65.0" ("none").
    [TestHook("GunPowdered.cannonDamages")]
    private static string Damages()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CannonTestHooks.Damages()");
        }

        if (CannonBallFlight.LastDamages.Count == 0)
        {
            return "none";
        }

        var parts = new List<string>();
        foreach (float d in CannonBallFlight.LastDamages)
        {
            parts.Add(F(d));
        }

        string damages = string.Join(", ", parts.ToArray());
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonTestHooks.Damages: returns {damages} (line 171)");
        }

        return damages;
    }

    /// How many trees / creatures the last ball passed.
    [TestHook("GunPowdered.cannonPassed")]
    private static int Passed()
    {
        return CannonBallFlight.LastPassed;
    }

    /// Effect bursts since the stock was placed: "fuse True, muzzle 1, impact 2" (fuse = any spark at the touch hole).
    [TestHook("GunPowdered.cannonEffects")]
    private static string Effects()
    {
        return "fuse " + (CannonEffects.FuseCount > _fuse0) + ", muzzle " + (CannonEffects.MuzzleCount - _muzzle0) +
               ", impact " + (CannonEffects.ImpactCount - _impact0);
    }

    // D-145: the ball that lies where the last shot stopped is the one that was fired
    private static string StoppedBall()
    {
        return string.IsNullOrEmpty(CannonBallFlight.LastBall)
            ? GunPowderedPrefabs.CannonBall
            : CannonBallFlight.LastBall;
    }

    /// D-145: the last shot's ball and damage before the momentum (cannon part + ball part), e.g. "GP_CannonBall:
    /// pierce 30, blunt 70, pickaxe 150, fire 10/s, tool tier 2".
    [TestHook("GunPowdered.cannonShotDamage")]
    private static string ShotDamageText()
    {
        return string.IsNullOrEmpty(CannonBallFlight.LastBall)
            ? "no shot yet"
            : CannonBallFlight.LastBall + ": " + CannonBallFlight.LastShotDamage;
    }

    /// Cannon Ball items (of the ball that was fired) lying within 1.5 m of where the last ball stopped.
    [TestHook("GunPowdered.cannonBallsAtStop")]
    private static int BallsAtStop()
    {
        return CannonBallFlight.LastStop.HasValue ? Drops(StoppedBall(), CannonBallFlight.LastStop.Value, DropMetres)
            : 0;
    }

    /// The player picks up the Cannon Ball lying where the last ball stopped. Returns true when it went into the
    /// inventory.
    [TestHook("GunPowdered.cannonPickBall")]
    private static bool PickBall()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CannonTestHooks.PickBall()");
        }

        Player p = Player.m_localPlayer;
        if (p == null || !CannonBallFlight.LastStop.HasValue)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CannonTestHooks.PickBall: returns false because p == null || " +
                        "!CannonBallFlight.LastStop.HasValue (line 201)");
            }

            return false;
        }

        foreach (ItemDrop d in Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None))
        {
            if (Utils.GetPrefabName(d.gameObject) == StoppedBall() &&
                Vector3.Distance(d.transform.position, CannonBallFlight.LastStop.Value) < DropMetres)
            {
                bool pickBall = p.Pickup(d.gameObject, false, false);
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"CannonTestHooks.PickBall: returns {pickBall} (line 204)");
                }

                return pickBall;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CannonTestHooks.PickBall: returns false (line 205)");
        }

        return false;
    }

    /// How many of a prefab the player carries (all stacks).
    [TestHook("GunPowdered.invCount")]
    private static int InvCount(string prefab)
    {
        return Player.m_localPlayer != null ? CannonInventory.Count(Player.m_localPlayer.GetInventory(), prefab) : -1;
    }
}
