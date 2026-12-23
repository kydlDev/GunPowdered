// MobileCannonTestHooks.Part2.cs - more members of MobileCannonTestHooks (class split: no class over 500 lines)

using System.Collections;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Infrastructure;
using GunPowdered.Features.MobileCannon.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

internal static partial class MobileCannonTestHooks
{
    private const float MuzzleDistance = 1.2f;
    private const float TouchHoleDistance = 1.3f;

    /// <summary>
    ///     "pitch P deg, barrel B deg, hover H": the stored elevation, the barrel's real tilt (+ = muzzle up) and
    ///     whether a crank handle with a hover text exists.
    /// </summary>
    [TestHook("GunPowdered.mobileCannonPitch")]
    private static string PitchInfo()
    {
        MobileCannonAim aim = Cannon != null ? Cannon.GetComponent<MobileCannonAim>() : null;
        if (aim == null || aim.BarrelPart == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "MobileCannonTestHooks.PitchInfo: returns \"no cannon\" because aim == null || aim.BarrelPart == " +
                        "null (line 194)");
            }

            return "no cannon";
        }

        Vector3 muzzleDir = -Cannon.transform.forward; // the model is turned: the muzzle points to the cart's back
        Vector3 barrelDir = aim.BarrelPart.forward;
        float tilt = Mathf.Asin(Mathf.Clamp(Vector3.Dot(barrelDir, Cannon.transform.up), -1f, 1f)) *
                     Mathf.Rad2Deg; // against the carriage
        float carriage =
            Mathf.Asin(Mathf.Clamp(Vector3.Dot(muzzleDir, Vector3.up), -1f, 1f)) *
            Mathf.Rad2Deg; // the carriage's own lean, muzzle side up = +
        MobileCannonCrank crank = Cannon.GetComponentInChildren<MobileCannonCrank>();
        string s = "pitch " + aim.Pitch.ToString("0.0") + " deg, barrel " + tilt.ToString("0.0") + " deg, carriage " +
                   carriage.ToString("0.0") + " deg, muzzle back " +
                   (Vector3.Dot(Vector3.ProjectOnPlane(barrelDir, Vector3.up).normalized, muzzleDir) > 0.9f)
                   + ", hover " + (crank != null ? crank.GetHoverText().Split('\n')[0] : "none");
        ModLog.Info("MobileCannonTestHooks: " + s);
        return s;
    }

    /// <summary>
    ///     Stands the local player next to the placed cannon's muzzle (1.2 m in front of it, facing it) and starts
    ///     loading there. Returns "loading" or the reason.
    /// </summary>
    [TestHook("GunPowdered.mobileCannonLoad")]
    private static string Load()
    {
        if (RuleLog.Due("MobileCannonTestHooks.Load", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Load", RuleLog.StatusSeconds, "MobileCannonTestHooks.Load()");
        }

        Player p = Player.m_localPlayer;
        MobileCannonGun gun = Cannon != null ? Cannon.GetComponent<MobileCannonGun>() : null;
        if (p == null || gun == null || gun.MuzzlePoint == null)
        {
            if (RuleLog.Due("MobileCannonTestHooks.Load:212", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTestHooks.Load:212", RuleLog.StatusSeconds,
                    "MobileCannonTestHooks.Load: returns \"no player or no cannon\" because p == null || gun == null " +
                        "|| gun.MuzzlePoint == null (line 212)");
            }

            return "no player or no cannon";
        }

        Vector3 outward = Vector3.ProjectOnPlane(gun.MuzzlePoint.forward, Vector3.up).normalized;
        StandAt(p, gun.MuzzlePoint.position + outward * MuzzleDistance, -outward);
        string loadResult = gun.Load(p) ? "loading" : "refused";
        if (RuleLog.Due("MobileCannonTestHooks.Load:215", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Load:215", RuleLog.StatusSeconds,
                $"MobileCannonTestHooks.Load: returns {loadResult} (line 215)");
        }

        return loadResult;
    }

    /// <summary>"loaded L, lit F, loading G".</summary>
    [TestHook("GunPowdered.mobileCannonGunState")]
    private static string GunState()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MobileCannonTestHooks.GunState()");
        }

        MobileCannonGun gun = Cannon != null ? Cannon.GetComponent<MobileCannonGun>() : null;
        string gunState = gun == null
            ? "no cannon"
            : "loaded " + gun.Loaded + ", lit " + gun.Lit + ", loading " + gun.Loading;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTestHooks.GunState: returns {gunState} (line 224)");
        }

        return gunState;
    }

    /// <summary>
    ///     Stands the local player beside the touch hole and lights the fuse with the torch in hand. Returns "lit" or
    ///     the reason.
    /// </summary>
    [TestHook("GunPowdered.mobileCannonLight")]
    private static string Light()
    {
        if (RuleLog.Due("MobileCannonTestHooks.Light", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Light", RuleLog.StatusSeconds, "MobileCannonTestHooks.Light()");
        }

        Player p = Player.m_localPlayer;
        MobileCannonGun gun = Cannon != null ? Cannon.GetComponent<MobileCannonGun>() : null;
        if (p == null || gun == null || gun.TouchHolePoint == null)
        {
            if (RuleLog.Due("MobileCannonTestHooks.Light:234", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTestHooks.Light:234", RuleLog.StatusSeconds,
                    "MobileCannonTestHooks.Light: returns \"no player or no cannon\" because p == null || gun == " +
                        "null || gun.TouchHolePoint == null (line 234)");
            }

            return "no player or no cannon";
        }

        Vector3 side = Cannon.transform.right;
        StandAt(p, gun.TouchHolePoint.position + side * TouchHoleDistance, -side);
        string why = gun.Light(p);
        string light = why ?? "lit";
        if (RuleLog.Due("MobileCannonTestHooks.Light:238", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Light:238", RuleLog.StatusSeconds,
                $"MobileCannonTestHooks.Light: returns {light} (line 238)");
        }

        return light;
    }

    /// <summary>
    ///     D-107: puts a vanilla piece (an Ashlands fortress wall / gate) on the ground <paramref name="metres" /> in
    ///     front of the Mobile Cannon's muzzle, facing it. Returns "target P at D m, health H".
    /// </summary>
    [TestHook("GunPowdered.mobileCannonTargetAhead")]
    private static string TargetAhead(string prefab, double metres)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTestHooks.TargetAhead(prefab={prefab}, metres={metres})");
        }

        MobileCannonGun gun = Cannon != null ? Cannon.GetComponent<MobileCannonGun>() : null;
        GameObject source = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        if (gun == null || gun.MuzzlePoint == null || source == null)
        {
            string targetAhead = "no cannon or no prefab " + prefab;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"MobileCannonTestHooks.TargetAhead: returns {targetAhead} because gun == null || " +
                        $"gun.MuzzlePoint == null || source == null (line 251)");
            }

            return targetAhead;
        }

        Vector3 dir = Vector3.ProjectOnPlane(-Cannon.transform.forward, Vector3.up)
            .normalized; // the muzzle points to the cart's back
        Vector3 at = gun.MuzzlePoint.position + dir * (float)metres;
        float h;
        if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(at, out h))
        {
            at.y = h;
        }

        _target = Object.Instantiate(source, at, Quaternion.LookRotation(-dir));
        string targetAheadResult =
            "target " + prefab + " at " + metres.ToString("0") + " m, health " + TargetHealth();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTestHooks.TargetAhead: returns {targetAheadResult} (line 257)");
        }

        return targetAheadResult;
    }

    /// <summary>The target's health (WearNTear / Destructible / MineRock5), e.g. "6000". "none" without a
    /// target.</summary>
    [TestHook("GunPowdered.mobileCannonTargetHealth")]
    private static string TargetHealth()
    {
        if (_target == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "MobileCannonTestHooks.TargetHealth: returns \"none\" because _target == null (line 264)");
            }

            return "none";
        }

        ZNetView v = _target.GetComponent<ZNetView>();
        WearNTear w = _target.GetComponent<WearNTear>();
        float max = w != null ? w.m_health : 0f;
        float now = v != null && v.IsValid() ? v.GetZDO().GetFloat(ZDOVars.s_health, max) : max;
        string s = now.ToString("0") + " of " + max.ToString("0");
        ModLog.Info("MobileCannonTestHooks: target " + _target.name + " health " + s);
        return s;
    }

    /// <summary>Removes the target piece. Returns "target removed".</summary>
    [TestHook("GunPowdered.mobileCannonTargetRemove")]
    private static string TargetRemove()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MobileCannonTestHooks.TargetRemove()");
        }

        if (_target != null)
        {
            ZNetView v = _target.GetComponent<ZNetView>();
            if (v != null && v.IsValid())
            {
                v.ClaimOwnership();
                ZNetScene.instance.Destroy(_target);
            }
        }

        _target = null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MobileCannonTestHooks.TargetRemove: returns \"target removed\" (line 281)");
        }

        return "target removed";
    }

    /// <summary>
    ///     Burning on the nearest creature of a prefab within 40 m (D-107): "burning True, per tick T, left L" (the
    ///     game's SE_Burning: 1 tick a second for 5 s), "burning False" or "no P".
    /// </summary>
    [TestHook("GunPowdered.burningOn")]
    private static string BurningOn(string prefab)
    {
        Player p = Player.m_localPlayer;
        Character best = null;
        float bestDist = 40f;
        foreach (Character c in Character.GetAllCharacters())
        {
            if (c == null || c == p || Utils.GetPrefabName(c.gameObject) != prefab)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "MobileCannonTestHooks.BurningOn: skips to the next item (continue) because c == null || c " +
                            "== p || Utils.GetPrefabName(c.gameObject) != prefab (line 294)");
                }

                continue;
            }

            float d = p != null ? Vector3.Distance(c.transform.position, p.transform.position) : 0f;
            if (d < bestDist)
            {
                best = c;
                bestDist = d;
            }
        }

        if (best == null)
        {
            string burningOnResult = "no " + prefab;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"MobileCannonTestHooks.BurningOn: returns {burningOnResult} because best == null (line 298)");
            }

            return burningOnResult;
        }

        StatusEffect se = best.GetSEMan() != null ? best.GetSEMan().GetStatusEffect(SEMan.s_statusEffectBurning) : null;
        if (se == null)
        {
            string burningOnValue = "burning False" + (best.IsDead() ? " (dead)" : "");
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"MobileCannonTestHooks.BurningOn: returns {burningOnValue} because se == null (line 300)");
            }

            return burningOnValue;
        }

        float perHit = (float)AccessTools.Field(se.GetType(), "m_fireDamagePerHit").GetValue(se);
        float left = (float)AccessTools.Field(se.GetType(), "m_fireDamageLeft").GetValue(se);
        string s = "burning True, per tick " + perHit.ToString("0.0") + ", left " + left.ToString("0.0");
        ModLog.Info("MobileCannonTestHooks: " + prefab + " " + s);
        return s;
    }

    /// <summary>The last cannon ball's flight report (CannonBallFlight): "flew D m, stopped at ...".</summary>
    [TestHook("GunPowdered.mobileCannonLastShot")]
    private static string LastShot()
    {
        string s = "flew " + CannonBallFlight.LastDistance.ToString("0") + " m, " + CannonBallFlight.LastReport;
        ModLog.Info("MobileCannonTestHooks: " + s);
        return s;
    }

    private static void StandAt(Player p, Vector3 at, Vector3 facing)
    {
        if (RuleLog.Due("MobileCannonTestHooks.StandAt", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.StandAt", RuleLog.StatusSeconds,
                $"MobileCannonTestHooks.StandAt(p={p}, at={at}, facing={facing})");
        }

        float h;
        if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(at, out h))
        {
            at.y = h;
        }

        Rigidbody body = p.GetComponent<Rigidbody>();
        p.transform.position = at;
        p.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(facing, Vector3.up).normalized);
        if (body != null)
        {
            body.position = at;
            body.rotation = p.transform.rotation;
            body.linearVelocity = Vector3.zero;
        }
    }

    /// <summary>
    ///     After a relog: takes the Mobile Cannon nearest to the local player (within 40 m) as the lab's cannon.
    ///     Returns "found at D m" or "none".
    /// </summary>
    [TestHook("GunPowdered.mobileCannonFind")]
    private static string Find()
    {
        if (RuleLog.Due("MobileCannonTestHooks.Find", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Find", RuleLog.StatusSeconds, "MobileCannonTestHooks.Find()");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.Due("MobileCannonTestHooks.Find:337", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTestHooks.Find:337", RuleLog.StatusSeconds,
                    "MobileCannonTestHooks.Find: returns \"no player\" because p == null (line 337)");
            }

            return "no player";
        }

        GameObject best = null;
        float bestDist = 40f;
        foreach (MobileCannonGun gun in Object.FindObjectsByType<MobileCannonGun>(FindObjectsSortMode.None))
        {
            float d = Vector3.Distance(gun.transform.position, p.transform.position);
            if (d < bestDist)
            {
                best = gun.gameObject;
                bestDist = d;
            }
        }

        Cannon = best;
        string find = best == null ? "none" : "found at " + bestDist.ToString("0") + " m";
        if (RuleLog.Due("MobileCannonTestHooks.Find:346", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Find:346", RuleLog.StatusSeconds,
                $"MobileCannonTestHooks.Find: returns {find} (line 346)");
        }

        return find;
    }
}
