// CannonMount.cs - The Cannon Stock piece with the Hand Cannon on it (D-052 addendum, D-053). Interacting ...

// kydl:read-only-observer - Humanoid / Player here is only the player who uses the stock; no creature is moved,
// commanded or spawned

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
    internal const string KeyMounted = "gp_cannon_mounted",
        KeyLoaded = "gp_cannon_loaded",
        KeyFuse = "gp_cannon_fuse",
        KeyYaw = "gp_cannon_yaw",
        KeyPitch = "gp_cannon_pitch",
        KeyBall = "gp_cannon_ball"; // D-145: which ball is loaded

    internal const string PivotName = "gp_pivot", BarrelName = "gp_barrel";
    private const float UseRange = 3.5f, AnimEvery = 1.2f, AnimTail = 0.9f, FuseSparkEvery = 0.12f, SyncEvery = 0.1f;
    private static readonly MethodInfo UseHandVisual = AccessTools.Method(typeof(Humanoid), "SetUseHandVisual");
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
        Muzzle = Deep(Barrel, "Muzzle");
        TouchHole = Deep(Barrel, "TouchHole");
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
                ModLog.Every("cannon-mount-" + GetInstanceID(), 30d, "CannonMount: mounted " + mounted + ", loaded " +
                                                                     z.GetBool(KeyLoaded)
                                                                     + ", aiming " + (CannonAim.Current == this) +
                                                                     ", yaw " + Fmt(z.GetFloat(KeyYaw)) + ", pitch " +
                                                                     Fmt(z.GetFloat(KeyPitch)));
            }
        }
        catch (NullReferenceException e)
        {
            ModLog.Warn(
                "CannonMount.Update: NullReferenceException - an object it used is not set or was taken away - " +
                e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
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
        string getHoverNameResult = ItemCatalog.CannonStock.Name;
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
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonMount.GetHoverText - tick {System.Environment.TickCount}");
        }

        if (!IsValid)
        {
            if (RuleLog.Due("CannonMount.GetHoverText:4", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.GetHoverText:4", RuleLog.StatusSeconds,
                    $"CannonMount.GetHoverText: returns '' because !IsValid - tick {System.Environment.TickCount}");
            }

            return "";
        }

        CannonStatus s = Status();
        string use = "[<color=yellow><b>$KEY_Use</b></color>] ",
            alt = "[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] ";
        string text;
        if (!s.Mounted)
        {
            text = ItemCatalog.CannonStock.Name + "\n" + use + "Mount " + ItemCatalog.Cannon.Name;
        }
        else if (Loading)
        {
            text = ItemCatalog.Cannon.Name + " (loading ...)";
        }
        else if (s.Lit)
        {
            text = ItemCatalog.Cannon.Name + " (the fuse burns!)";
        }
        else if (!s.Loaded)
        {
            text = ItemCatalog.Cannon.Name + " (empty)\n" + use + "Load (" + PowderPerShot() + " Gunpowder + 1 " +
                   ItemCatalog.CannonBall.Name + " or better)\n" + alt + "Take the cannon off";
        }
        else
        {
            text = ItemCatalog.Cannon.Name + " (loaded)\n" + use + (CannonAim.Current == this ? "Stop aiming" : "Aim") +
                   "\n" + alt + "Take the cannon off";
        }

        string getHoverText = Localization.instance != null ? Localization.instance.Localize(text) : text;
        if (RuleLog.Due("CannonMount.GetHoverText:162", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.GetHoverText:162", RuleLog.StatusSeconds,
                $"CannonMount.GetHoverText: returns {getHoverText} (line 162)");
        }

        return getHoverText;
    }

    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        if (RuleLog.Due("CannonMount.Interact", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Interact", RuleLog.StatusSeconds,
                $"CannonMount.Interact(user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, " +
                    $"alt={RuleLog.Shown(alt)})");
        }

        var p = user as Player;
        if (hold || p == null || p != Player.m_localPlayer || !IsValid)
        {
            if (RuleLog.Due("CannonMount.Interact:169", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Interact:169", RuleLog.StatusSeconds,
                    "CannonMount.Interact: returns false because hold || p == null || p != Player.m_localPlayer || " +
                        "!IsValid (line 169)");
            }

            return false;
        }

        CannonStatus s = Status();
        if (alt)
        {
            bool unmount = Unmount(p, s);
            if (RuleLog.Due("CannonMount.Interact:171", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Interact:171", RuleLog.StatusSeconds,
                    $"CannonMount.Interact: returns {unmount} because alt (line 171)");
            }

            return unmount;
        }

        if (!s.Mounted)
        {
            bool interactResult = Mount(p, s);
            if (RuleLog.Due("CannonMount.Interact:172", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Interact:172", RuleLog.StatusSeconds,
                    $"CannonMount.Interact: returns {interactResult} because !s.Mounted (line 172)");
            }

            return interactResult;
        }

        if (Loading || CannonAim.Current == this)
        {
            if (RuleLog.Due("CannonMount.Interact:173", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Interact:173", RuleLog.StatusSeconds,
                    $"CannonMount.Interact: returns false because _loading || CannonAim.Current == this (line 173) - " +
                        $"user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, alt={RuleLog.Shown(alt)}, " +
                        $"loading={RuleLog.Shown(Loading)}");
            }

            return false;
        } // the aim itself ends on the next Use press

        if (!s.Loaded)
        {
            bool loadResult = Load(p, s);
            if (RuleLog.Due("CannonMount.Interact:174", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Interact:174", RuleLog.StatusSeconds,
                    $"CannonMount.Interact: returns {loadResult} because !s.Loaded (line 174)");
            }

            return loadResult;
        }

        string why = CannonStateRules.WhyNotAim(s);
        if (why != null)
        {
            bool tell = Tell(p, why);
            if (RuleLog.Due("CannonMount.Interact:176", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Interact:176", RuleLog.StatusSeconds,
                    $"CannonMount.Interact: returns {tell} because why != null (line 176)");
            }

            return tell;
        }

        bool begin = CannonAim.Begin(this, p);
        if (RuleLog.Due("CannonMount.Interact:177", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Interact:177", RuleLog.StatusSeconds,
                $"CannonMount.Interact: returns {begin} (line 177)");
        }

        return begin;
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonMount.UseItem(user={RuleLog.Shown(user)}, item={RuleLog.Shown(item)})");
        }

        var p = user as Player;
        if (p == null || item == null || item.m_dropPrefab == null ||
            item.m_dropPrefab.name != GunPowderedPrefabs.Cannon || !IsValid)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CannonMount.UseItem: returns false because p == null || item == null || item.m_dropPrefab == " +
                        "null || item.m_dropPrefab.name != GunPowderedPrefabs.Cannon || !IsValid (line 184)");
            }

            return false;
        }

        bool useItem = Mount(p, Status());
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CannonMount.UseItem: returns {useItem} (line 185)");
        }

        return useItem;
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
        var status = new CannonStatus(z.GetBool(KeyMounted), loaded, loaded && FuseBurning(z.GetLong(KeyFuse)));
        if (RuleLog.Due("CannonMount.Status:65", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Status:65", RuleLog.StatusSeconds,
                $"CannonMount.Status: returns {status} (line 65)");
        }

        return status;
    }

    private static bool FuseBurning(long fuse)
    {
        if (RuleLog.Due("CannonMount.FuseBurning", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.FuseBurning", RuleLog.StatusSeconds,
                $"CannonMount.FuseBurning(fuse={RuleLog.Shown(fuse)})");
        }

        if (fuse == 0L || ZNet.instance == null)
        {
            if (RuleLog.Due("CannonMount.FuseBurning:7", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.FuseBurning:7", RuleLog.StatusSeconds,
                    $"CannonMount.FuseBurning: returns false because fuse == 0L || ZNet.instance == null - " +
                        $"fuse={RuleLog.Shown(fuse)}");
            }

            return false;
        }

        double since = ZNet.instance.GetTimeSeconds() - fuse / 1000d;
        bool fuseBurning = since >= 0d && since < ModSettings.CannonFuseSeconds.Value;
        if (RuleLog.Due("CannonMount.FuseBurning:100", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.FuseBurning:100", RuleLog.StatusSeconds,
                $"CannonMount.FuseBurning: returns {fuseBurning} (line 100)");
        }

        return fuseBurning;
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
        if (flat.sqrMagnitude > 0.0001f)
        {
            _localYaw = Mathf.DeltaAngle(transform.eulerAngles.y, Quaternion.LookRotation(flat).eulerAngles.y);
        }

        float speed = Speed();
        var s = default(LaunchSolution);
        for (int i = 0; i < 2; i++) // the muzzle moves with the pitch: solve, turn, solve again from where it is now
        {
            ShowAim(_localYaw, _localPitch);
            s = LaunchSolver.Solve(ToArc(Muzzle.position), ToArc(spot), speed, ModSettings.CannonGravity.Value,
                Time.fixedDeltaTime);
            _localPitch = s.ElevationDegrees;
        }

        ShowAim(_localYaw, _localPitch);
        reachable = s.Reachable;
        if (Time.time - _lastSync >= SyncEvery && _nview.IsOwner())
        {
            _lastSync = Time.time;
            _nview.GetZDO().Set(KeyYaw, _localYaw);
            _nview.GetZDO().Set(KeyPitch, _localPitch);
        }

        Vector3 aimAtResult = new Vector3(s.Direction.X, s.Direction.Y, s.Direction.Z) * speed;
        if (RuleLog.Due("CannonMount.AimAt:140", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.AimAt:140", RuleLog.StatusSeconds,
                $"CannonMount.AimAt: returns {aimAtResult} (line 140)");
        }

        return aimAtResult;
    }

    /// <summary>The ball's launch speed: the one that carries it the range at the stock's tilt (D-052).</summary>
    internal static float Speed()
    {
        float speedResult = CannonRules.SpeedForRange(ModSettings.CannonRange.Value, ModSettings.CannonGravity.Value,
            ModSettings.CannonPitch.Value);
        if (RuleLog.Due("CannonMount.Speed:9", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Speed:9", RuleLog.StatusSeconds,
                $"CannonMount.Speed: returns {RuleLog.Shown(speedResult)}");
        }

        return speedResult;
    }
}
