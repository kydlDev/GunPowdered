// CannonMount.cs - The Cannon Stock piece with the Hand Cannon on it (D-052 addendum, D-053). Interacting ...

// kydl:read-only-observer - Humanoid / Player here is only the player who uses the stock; no creature is moved,
// commanded or spawned

using GunPowdered.Integrations.Valheim;
using System;
using System.Reflection;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Grenades.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     The Cannon Stock piece with the Hand Cannon on it (D-052 addendum, D-053). Interacting mounts the cannon from
///     the inventory, then loads it at the muzzle (gunpowder + a Cannon Ball, 4 s, the ball in the player's hand), then
///     starts aiming from the stock (CannonAim). Shift + interact takes the cannon (and its load) back. Breaking or
///     dismantling the stock drops the cannon (and its load) next to the wood. The state lives in the stock's ZDO:
///     mounted, loaded, the fuse's world time (ms) and the aim (yaw / pitch); the client that acts claims the stock
///     first. Every client shows the barrel, its aim and the fuse / muzzle effects from that state.
/// </summary>
internal sealed partial class CannonMount : MonoBehaviour, Hoverable, Interactable
{
    private const double StatusLogSeconds = 30d;
    private const float SmallestSquare = 0.0001f;
    private const int AimPasses = 2;

    internal const string KeyMounted = "gp_cannon_mounted",
        KeyLoaded = "gp_cannon_loaded",
        KeyFuse = "gp_cannon_fuse",
        KeyYaw = "gp_cannon_yaw",
        KeyPitch = "gp_cannon_pitch",
        KeyBall = "gp_cannon_ball"; // D-145: which ball is loaded

    internal const string PivotName = "gp_pivot", BarrelName = "gp_barrel";
    private const float UseRange = 3.5f, AnimEvery = 1.2f, AnimTail = 0.9f, FuseSparkEvery = 0.12f, SyncEvery = 0.1f;
    private float _lastSync, _localYaw, _localPitch;
    private bool _fireQueued;

    private ZNetView _nview;
    private Transform _pivot;

    internal bool Loading { get; private set; }

    internal Transform Muzzle { get; private set; }

    internal Transform TouchHole { get; private set; }

    internal Transform Barrel { get; private set; }

    internal bool IsValid => _nview != null && _nview.IsValid();

    private void Awake()
    {
        _nview = GetComponent<ZNetView>();
        _pivot = transform.Find(PivotName);
        Barrel = _pivot != null ? _pivot.Find(BarrelName) : null;
        Muzzle = PrefabParts.FindChild(Barrel, "Muzzle");
        TouchHole = PrefabParts.FindChild(Barrel, "TouchHole");
        WearNTear wnt = GetComponent<WearNTear>();
        if (wnt != null)
        {
            wnt.m_onDestroyed = (Action)Delegate.Combine(wnt.m_onDestroyed, new Action(OnDestroyed));
        }

        if (Barrel == null || Muzzle == null)
        {
            ModLog.Warn("CannonMount: stock without barrel parts (barrel " + (Barrel != null) + ", muzzle " +
                        (Muzzle != null) + ")");
        }
    }

    private void Update()
    {
        try
        {
            if (!IsValid)
            {
                if (RuleLog.Due("CannonMount.Update:72", RuleLog.StatusSeconds))
                {
                    ModLog.Every("CannonMount.Update:72", RuleLog.StatusSeconds,
                        $"CannonMount.Update: returns because !IsValid (line 72) - tick " +
                            $"{System.Environment.TickCount}");
                }

                return;
            }

            ZDO z = _nview.GetZDO();
            bool mounted = z.GetBool(KeyMounted);
            if (Barrel != null && Barrel.gameObject.activeSelf != mounted)
            {
                Barrel.gameObject.SetActive(mounted);
            }

            if (CannonAim.Current == this)
            {
                CannonAim.Tick(this);
            }
            else
            {
                ShowAim(z.GetFloat(KeyYaw), z.GetFloat(KeyPitch, ModSettings.CannonPitch.Value));
            }

            if (RuleLog.IsOn())
            {
                ModLog.Every("cannon-mount-" + GetInstanceID(), StatusLogSeconds, "CannonMount: mounted " + mounted
                    + ", loaded " +
                                                                     z.GetBool(KeyLoaded)
                                                                     + ", aiming " + (CannonAim.Current == this) +
                                                                     ", yaw " + CannonMountText.Fmt(z.GetFloat(KeyYaw))
                                                                         + ", pitch " +
                                                                     CannonMountText.Fmt(z.GetFloat(KeyPitch)));
            }
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("CannonMount.Update: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("CannonMount.Update: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
    }

    private void OnDisable()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonMount.OnDisable - tick {System.Environment.TickCount}");
        }

        if (CannonAim.Current == this)
        {
            CannonAim.End("the stock is gone");
        }
    }

    public string GetHoverName()
    {
        string getHoverNameResult = CannonMountText.StockName;
        if (RuleLog.Due("CannonMount.GetHoverName:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.GetHoverName:1", RuleLog.StatusSeconds,
                $"CannonMount.GetHoverName: returns {RuleLog.Shown(getHoverNameResult)}");
        }

        return getHoverNameResult;
    }

    public float GetHoverOffset()
    {
        if (RuleLog.Due("CannonMount.GetHoverOffset:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.GetHoverOffset:3", RuleLog.StatusSeconds,
                $"CannonMount.GetHoverOffset: returns 0f - tick {System.Environment.TickCount}");
        }

        return 0f;
    }

    public string GetHoverText()
    {
        string shown = IsValid ? CannonMountText.Hover(Status(), Loading, CannonAim.Current == this) : "";
        if (RuleLog.Due("CannonMount.GetHoverText", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.GetHoverText", RuleLog.StatusSeconds,
                $"CannonMount.GetHoverText: returns '{shown}'");
        }

        return shown;
    }

    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        var p = user as Player;
        bool ours = !hold && p != null && p == Player.m_localPlayer && IsValid;
        bool done = ours && Use(p, Status(), alt);
        if (RuleLog.Due("CannonMount.Interact", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Interact", RuleLog.StatusSeconds,
                $"CannonMount.Interact: a press of this client's player {ours}, take off {alt}, returns {done}");
        }

        return done;
    }

    /// <summary>One press: take off, mount, load or aim. The aim itself ends on the next Use press.</summary>
    private bool Use(Player p, CannonStatus s, bool alt)
    {
        bool done;
        if (alt)
        {
            done = Unmount(p, s);
        }
        else if (!s.Mounted)
        {
            done = Mount(p, s);
        }
        else if (Loading || CannonAim.Current == this)
        {
            done = false;
        }
        else if (!s.Loaded)
        {
            done = Load(p, s);
        }
        else
        {
            string why = CannonStateRules.WhyNotAim(s);
            done = why != null ? CannonMountText.Tell(p, why) : CannonAim.Begin(this, p);
        }

        ModLog.Verbose($"CannonMount.Use: {s}, take off {alt}, returns {done}");
        return done;
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        var p = user as Player;
        bool cannon = item != null && item.m_dropPrefab != null &&
                      item.m_dropPrefab.name == GunPowderedPrefabs.Cannon;
        bool mounted = cannon && p != null && IsValid && Mount(p, Status());
        ModLog.Verbose($"CannonMount.UseItem: a Hand Cannon {cannon}, returns {mounted}");
        return mounted;
    }

    internal CannonStatus Status()
    {
        if (RuleLog.Due("CannonMount.Status", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Status", RuleLog.StatusSeconds,
                $"CannonMount.Status - tick {System.Environment.TickCount}");
        }

        if (!IsValid)
        {
            CannonStatus statusResult = new CannonStatus(false, false, false);
            if (RuleLog.Due("CannonMount.Status:5", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Status:5", RuleLog.StatusSeconds,
                    $"CannonMount.Status: returns {RuleLog.Shown(statusResult)} because !IsValid");
            }

            return statusResult;
        }

        ZDO z = _nview.GetZDO();
        bool loaded = z.GetBool(KeyLoaded);
        var status = new CannonStatus(z.GetBool(KeyMounted), loaded, loaded
            && CannonLoading.FuseBurning(z.GetLong(KeyFuse)));
        if (RuleLog.Due("CannonMount.Status:65", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Status:65", RuleLog.StatusSeconds,
                $"CannonMount.Status: returns {status} (line 65)");
        }

        return status;
    }

    /// <summary>
    ///     Turns the barrel to the aim: yaw degrees about the stock's up axis, pitch degrees above the horizon. Local
    ///     only.
    /// </summary>
    internal void ShowAim(float yaw, float pitch)
    {
        if (RuleLog.Due("CannonMount.ShowAim", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.ShowAim", RuleLog.StatusSeconds,
                $"CannonMount.ShowAim(yaw={RuleLog.Shown(yaw)}, pitch={RuleLog.Shown(pitch)})");
        }

        if (_pivot == null || Barrel == null)
        {
            if (RuleLog.Due("CannonMount.ShowAim:8", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.ShowAim:8", RuleLog.StatusSeconds,
                    $"CannonMount.ShowAim: returns because _pivot == null || Barrel == null - " +
                        $"yaw={RuleLog.Shown(yaw)}, pitch={RuleLog.Shown(pitch)}, _pivot={RuleLog.Shown(_pivot)}");
            }

            return;
        }

        _pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Barrel.localRotation = Quaternion.Euler(-pitch, 0f, 0f);
    }

    /// <summary>
    ///     Aims the barrel at a spot (the aiming player): sets yaw and pitch for the low arc at the cannon's speed and
    ///     stores them for the others (at most every 0.1 s). Expected outcome: the launch velocity from the muzzle;
    ///     reachable false when the spot is out of reach.
    /// </summary>
    internal Vector3 AimAt(Vector3 spot, out bool reachable)
    {
        if (RuleLog.Due("CannonMount.AimAt", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.AimAt", RuleLog.StatusSeconds, $"CannonMount.AimAt(spot={RuleLog.Shown(spot)})");
        }

        reachable = false;
        if (_pivot == null || Muzzle == null)
        {
            Vector3 aimAt = Vector3.zero;
            if (RuleLog.Due("CannonMount.AimAt:120", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.AimAt:120", RuleLog.StatusSeconds,
                    $"CannonMount.AimAt: returns {aimAt} because _pivot == null || _muzzle == null (line 120)");
            }

            return aimAt;
        }

        Vector3 flat = spot - transform.position;
        flat.y = 0f;
        if (flat.sqrMagnitude > SmallestSquare)
        {
            _localYaw = Mathf.DeltaAngle(transform.eulerAngles.y, Quaternion.LookRotation(flat).eulerAngles.y);
        }

        float speed = CannonLaunch.Speed();
        Vector3 direction = Vector3.zero;
        for (int i =
            0; i < AimPasses; i++) // the muzzle moves with the pitch: solve, turn, solve again from where it is now
        {
            ShowAim(_localYaw, _localPitch);
            direction = CannonLaunch.Aim(Muzzle.position, spot, speed, out _localPitch, out reachable);
        }

        ShowAim(_localYaw, _localPitch);
        if (Time.time - _lastSync >= SyncEvery && _nview.IsOwner())
        {
            _lastSync = Time.time;
            _nview.GetZDO().Set(KeyYaw, _localYaw);
            _nview.GetZDO().Set(KeyPitch, _localPitch);
        }

        Vector3 aimAtResult = direction * speed;
        if (RuleLog.Due("CannonMount.AimAt:140", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.AimAt:140", RuleLog.StatusSeconds,
                $"CannonMount.AimAt: returns {aimAtResult} (line 140)");
        }

        return aimAtResult;
    }

}
