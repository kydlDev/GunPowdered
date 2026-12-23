// MobileCannonTestHooks.cs - TestLab hooks for the Mobile Cannon (D-104). The cannon is placed, grabbed and pulled ...

using System.Collections;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Infrastructure;
using GunPowdered.Features.MobileCannon.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     TestLab hooks for the Mobile Cannon (D-104). The cannon is placed, grabbed and pulled through the game's own
///     cart code (Vagon.Interact and its joint); only the walking is driven by the hook, because the lab has no walk
///     step.
/// </summary>
internal static partial class MobileCannonTestHooks
{
    private const float StandHeight = 0.05f;
    private const float PullDistance = 0.1f;

    private static Vector3 _placedAt;

    private static GameObject _target;

    internal static GameObject Cannon { get; private set; }

    /// <summary>The built prefab: "cart True, pull (x, y, z), colliders N, model True, wheels W".</summary>
    [TestHook("GunPowdered.mobileCannonInfo")]
    private static string Info()
    {
        if (RuleLog.Due("MobileCannonTestHooks.Info", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Info", RuleLog.StatusSeconds, "MobileCannonTestHooks.Info()");
        }

        GameObject prefab = ZNetScene.instance != null
            ? ZNetScene.instance.GetPrefab(GunPowderedPrefabs.MobileCannon)
            : null;
        Vagon vagon = prefab != null ? prefab.GetComponent<Vagon>() : null;
        if (vagon == null)
        {
            const string info = "no cart in " + GunPowderedPrefabs.MobileCannon;
            if (RuleLog.Due("MobileCannonTestHooks.Info:28", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTestHooks.Info:28", RuleLog.StatusSeconds,
                    $"MobileCannonTestHooks.Info: returns {info} because vagon == null (line 28)");
            }

            return info;
        }

        int colliders = 0;
        foreach (Collider c in prefab.GetComponentsInChildren<Collider>(true))
        {
            if (c.enabled && !c.isTrigger)
            {
                colliders++;
            }
        }

        bool model = prefab.transform.Find(MobileCannonSetup.ModelName) != null;
        return "cart True, pull " + vagon.m_attachPoint.localPosition.ToString("0.00") + ", colliders " + colliders +
               ", model " + model
               + ", wheels " + (vagon.m_wheels != null ? vagon.m_wheels.Length : 0) + ", storage " +
               (prefab.GetComponentInChildren<Container>(true) != null);
    }

    /// <summary>
    ///     Builds a Mobile Cannon <paramref name="metres" /> in front of the local player with its trail towards the
    ///     player. Returns "placed at (x, y, z)".
    /// </summary>
    [TestHook("GunPowdered.mobileCannonPlace")]
    private static string Place(double metres)
    {
        if (RuleLog.Due("MobileCannonTestHooks.Place", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Place", RuleLog.StatusSeconds,
                $"MobileCannonTestHooks.Place(metres={metres})");
        }

        Player p = Player.m_localPlayer;
        GameObject prefab = ZNetScene.instance != null
            ? ZNetScene.instance.GetPrefab(GunPowderedPrefabs.MobileCannon)
            : null;
        if (p == null || prefab == null)
        {
            if (RuleLog.Due("MobileCannonTestHooks.Place:43", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTestHooks.Place:43", RuleLog.StatusSeconds,
                    "MobileCannonTestHooks.Place: returns \"no player or no prefab\" because p == null || prefab == " +
                        "null (line 43)");
            }

            return "no player or no prefab";
        }

        Vector3 at = p.transform.position + p.transform.forward * (float)metres;
        at.y = AshlandsTestHooks.Ground(at) +
               // the loaded heightmap first (a19ash2: GetGroundHeight answered 18 m low in a fresh Ashlands zone)
               StandHeight;
        Cannon = Object.Instantiate(prefab, at, Quaternion.LookRotation(-p.transform.forward));
        _placedAt = at;
        TrackCannon(Cannon);
        string place = "placed at " + at.ToString("0.0");
        if (RuleLog.Due("MobileCannonTestHooks.Place:49", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Place:49", RuleLog.StatusSeconds,
                $"MobileCannonTestHooks.Place: returns {place} (line 49)");
        }

        return place;
    }

    /// <summary>
    ///     a19ash2 (Claude-Agent-20): a test cannon on the arena lost 3.5 health with no fire placed, and nothing in
    ///     the log or the flight dump ("tracked 0") showed its height, speed or health over time. The test cannon is
    ///     tracked from now on, so a failed test's flight dump shows them every second.
    /// </summary>
    private static void TrackCannon(GameObject cannon)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTestHooks.TrackCannon(cannon={cannon})");
        }

        WearNTear wear = cannon != null ? cannon.GetComponent<WearNTear>() : null;
        Rigidbody body = cannon != null ? cannon.GetComponent<Rigidbody>() : null;
        if (wear == null)
        {
            ModLog.Warn(
                "MobileCannonTestHooks.TrackCannon: the placed cannon has no WearNTear - not tracked (health cannot " +
                    "be read)");
            return;
        }

        bool tracked = FlightRecorder.Track(wear, "test Mobile Cannon",
            () =>
                $"health {wear.GetHealthPercentage() * 100f:0.0} %, y {wear.transform.position.y:0.00} m, speed " +
                    $"{(body != null ? body.linearVelocity.magnitude : 0f):0.00} m/s");
        ModLog.Verbose("MobileCannonTestHooks.TrackCannon: tracked " + tracked);
    }

    /// <summary>
    ///     Puts the local player at the trail end, facing away from the cannon, and presses E on the cart (the game
    ///     attaches next frame). Returns "grab asked".
    /// </summary>
    [TestHook("GunPowdered.mobileCannonGrab")]
    private static string Grab()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MobileCannonTestHooks.Grab()");
        }

        Player p = Player.m_localPlayer;
        Vagon vagon = Cannon != null ? Cannon.GetComponent<Vagon>() : null;
        if (p == null || vagon == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "MobileCannonTestHooks.Grab: returns \"no player or no cannon\" because p == null || vagon == " +
                        "null (line 73)");
            }

            return "no player or no cannon";
        }

        Vector3 pull = vagon.m_attachPoint.position - vagon.m_attachOffset;
        Vector3 away = Cannon.transform.forward;
        Rigidbody body = p.GetComponent<Rigidbody>();
        p.transform.position = pull + away * PullDistance;
        p.transform.rotation = Quaternion.LookRotation(away);
        if (body != null)
        {
            body.position = p.transform.position; // the body, or the next physics step puts the player back
            body.rotation = p.transform.rotation;
            body.linearVelocity = Vector3.zero;
        }

        p.SetLookDir(away);
        // a20g16 run 1 (mobilecannon-pull red, "hitched -> False"): since D-182 E grabs only while the camera looks at
        // the handle (MobileCannonLook, the game's hover ray); facing away the ray missed the cannon (metres NaN) and E
        // loaded instead. A player looks at the handle when pressing E: the camera looks at it from 2.5 m out at eye
        // height for this one press, then goes back.
        GameCamera gc = GameCamera.instance;
        Vector3 camPos = Vector3.zero;
        Quaternion camRot = Quaternion.identity;
        if (gc != null)
        {
            camPos = gc.transform.position;
            camRot = gc.transform.rotation;
            Vector3 eye = vagon.m_attachPoint.position + away * 2.5f + Vector3.up * 1.6f;
            gc.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(vagon.m_attachPoint.position - eye));
        }
        else
        {
            ModLog.Warn("MobileCannonTestHooks.Grab: no game camera - E may load instead of grab (D-182 handle look)");
        }

        vagon.Interact(p, false, false); // the game's cart always answers false; it attaches in its next Update
        if (gc != null)
        {
            gc.transform.SetPositionAndRotation(camPos, camRot);
        }

        string grabResult = "grab asked at " + p.transform.position.ToString("0.0");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTestHooks.Grab: returns {grabResult} (line 102)");
        }

        return grabResult;
    }

    /// <summary>True while the local player is hitched to the placed cannon.</summary>
    [TestHook("GunPowdered.mobileCannonAttached")]
    private static bool Attached()
    {
        if (RuleLog.Due("MobileCannonTestHooks.Attached", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Attached", RuleLog.StatusSeconds, "MobileCannonTestHooks.Attached()");
        }

        Vagon vagon = Cannon != null ? Cannon.GetComponent<Vagon>() : null;
        bool attachedResult =
            vagon != null && Player.m_localPlayer != null && vagon.IsAttached(Player.m_localPlayer);
        if (RuleLog.Due("MobileCannonTestHooks.Attached:111", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Attached:111", RuleLog.StatusSeconds,
                $"MobileCannonTestHooks.Attached: returns {attachedResult} (line 111)");
        }

        return attachedResult;
    }

    /// <summary>
    ///     Walks the local player <paramref name="metres" /> straight on over <paramref name="seconds" /> (physics
    ///     steps). Returns "walking".
    /// </summary>
    [TestHook("GunPowdered.mobileCannonWalk")]
    private static string Walk(double metres, double seconds)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTestHooks.Walk(metres={metres}, seconds={seconds})");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("MobileCannonTestHooks.Walk: returns \"no player\" because p == null (line 120)");
            }

            return "no player";
        }

        p.StartCoroutine(WalkRoutine(p, (float)metres, (float)seconds));
        string walkResult = "walking " + metres.ToString("0.0") + " m in " + seconds.ToString("0.0") + " s";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTestHooks.Walk: returns {walkResult} (line 122)");
        }

        return walkResult;
    }

    private static IEnumerator WalkRoutine(Player p, float metres, float seconds)
    {
        Rigidbody body = p.GetComponent<Rigidbody>();
        Vector3 dir = p.transform.forward;
        float done = 0f, speed = metres / Mathf.Max(0.1f, seconds);
        var wait = new WaitForFixedUpdate();
        while (done < metres && p != null && body != null)
        {
            float step = speed * Time.fixedDeltaTime;
            Vector3 next = body.position + dir * step;
            float h;
            if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(next, out h))
            {
                next.y = h;
            }

            body.MovePosition(next);
            done += step;
            yield return wait;
        }

        ModLog.Info("MobileCannonTestHooks: walked " + done.ToString("0.0") + " m");
    }

    /// <summary>
    ///     "moved D m, wheels W deg, attached A": how far the placed cannon has rolled from where it was built and how
    ///     far its wheels turned.
    /// </summary>
    [TestHook("GunPowdered.mobileCannonState")]
    private static string State()
    {
        if (Cannon == null)
        {
            if (RuleLog.Due("MobileCannonTestHooks.State:148", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTestHooks.State:148", RuleLog.StatusSeconds,
                    "MobileCannonTestHooks.State: returns \"no cannon\" because _cannon == null (line 148)");
            }

            return "no cannon";
        }

        MobileCannonWheels wheels = Cannon.GetComponent<MobileCannonWheels>();
        float moved = Vector3.Distance(new Vector3(Cannon.transform.position.x, 0f, Cannon.transform.position.z),
            new Vector3(_placedAt.x, 0f, _placedAt.z));
        string s = "moved " + moved.ToString("0.0") + " m, wheels " +
                   (wheels != null ? wheels.TurnedDegrees.ToString("0") : "?") + " deg, attached " + Attached();
        ModLog.Info("MobileCannonTestHooks: " + s);
        return s;
    }

    /// <summary>Lets go of the cannon and removes it. Returns "removed".</summary>
    [TestHook("GunPowdered.mobileCannonRemove")]
    private static string Remove()
    {
        if (RuleLog.Due("MobileCannonTestHooks.Remove", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Remove", RuleLog.StatusSeconds, "MobileCannonTestHooks.Remove()");
        }

        if (Cannon == null)
        {
            return "nothing to remove";
        }

        ZNetView view = Cannon.GetComponent<ZNetView>();
        if (view != null && view.IsValid())
        {
            view.Destroy();
        }
        else
        {
            Object.Destroy(Cannon);
        }

        Cannon = null;
        if (RuleLog.Due("MobileCannonTestHooks.Remove:165", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTestHooks.Remove:165", RuleLog.StatusSeconds,
                "MobileCannonTestHooks.Remove: returns \"removed\" (line 165)");
        }

        return "removed";
    }

    /// <summary>
    ///     "max speed S m/s, stamina used U, facing A deg": the hitched local player's fastest speed and stamina since
    ///     the hitch, and how far they look away from the cannon.
    /// </summary>
    [TestHook("GunPowdered.mobileCannonPullStats")]
    private static string PullStats()
    {
        Player p = Player.m_localPlayer;
        MobileCannonPull pull = Cannon != null ? Cannon.GetComponent<MobileCannonPull>() : null;
        if (p == null || pull == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "MobileCannonTestHooks.PullStats: returns \"no player or no cannon\" because p == null || pull " +
                        "== null (line 173)");
            }

            return "no player or no cannon";
        }

        float facing =
            Quaternion.Angle(Quaternion.LookRotation(Vector3.ProjectOnPlane(p.transform.forward, Vector3.up)),
                pull.FacingFor(p));
        string s = "max speed " + pull.MaxSpeedSeen.ToString("0.0") + " m/s, stamina used " +
                   pull.StaminaUsed.ToString("0.0") + ", facing " + facing.ToString("0") + " deg, hands on handle " +
                   pull.HandsOnHandle;
        ModLog.Info("MobileCannonTestHooks: " + s);
        return s;
    }

    /// <summary>
    ///     Turns the placed cannon's crank by <paramref name="notches" /> wheel notches through the same RPC as the
    ///     mouse wheel. Returns "turned N".
    /// </summary>
    [TestHook("GunPowdered.mobileCannonCrank")]
    private static string Crank(int notches)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTestHooks.Crank(notches={notches})");
        }

        MobileCannonAim aim = Cannon != null ? Cannon.GetComponent<MobileCannonAim>() : null;
        if (aim == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("MobileCannonTestHooks.Crank: returns \"no cannon\" because aim == null (line 185)");
            }

            return "no cannon";
        }

        string crankResult = aim.Turn(notches) ? "turned " + notches : "not sent";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTestHooks.Crank: returns {crankResult} (line 186)");
        }

        return crankResult;
    }
}
