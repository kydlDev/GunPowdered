// AsksvinTowTestHooks.cs - TestLab hooks for the Asksvin harness and towing (D-116). The harness goes on through ...

using System.Collections.Generic;
using System.Linq;
using System.Text;
using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     TestLab hooks for the Asksvin harness and towing (D-116). The harness goes on through the game's own
///     Tameable.UseItem (our patch), hitching through the tow ring's E; the Asksvin moves by the game's own follow AI,
///     so the tow joint is tested with a real moving animal.
/// </summary>
internal static partial class AsksvinTowTestHooks
{
    private const float SameZ = 0.06f;
    private const float StandHeight = 0.1f;

    /// <summary>The lab's Asksvin (asksvinSpawn / asksvinFind), for the ground and obstacle hooks in
    /// TowGroundTestHooks.</summary>
    internal static GameObject Animal { get; private set; }

    /// <summary>Where the lab's cannon stood when a follow / drive started (the towing checks measure from
    /// it).</summary>
    internal static Vector3 CannonStart { get; set; }

    /// <summary>
    ///     A second camera drawn over the game camera, looking at the Asksvin's saddle (shared name with the musket's
    ///     free camera, so freeCamOff removes it). Returns its position.
    /// </summary>
    [TestHook("GunPowdered.freeCamOnAsksvin")]
    internal static string FreeCamOnAsksvin(double azimuth, double elevation, double metres)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"AsksvinTowTestHooks.FreeCamOnAsksvin(azimuth={azimuth}, elevation={elevation}, metres={metres})");
        }

        Camera main = Camera.main;
        if (Animal == null || main == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "AsksvinTowTestHooks.FreeCamOnAsksvin: returns \"no Asksvin or main camera\" because _animal == " +
                        "null || main == null (line 29)");
            }

            return "no Asksvin or main camera";
        }

        var go = GameObject.Find("gp_freecam");
        if (go == null)
        {
            go = new GameObject("gp_freecam");
            go.AddComponent<Camera>();
        }

        HitchCamFollow still = go.GetComponent<HitchCamFollow>();
        if (still != null)
        {
            still.enabled = false; // a still camera again (freeCamOnHitch turns the follower on after this)
        }

        Camera cam = go.GetComponent<Camera>();
        cam.CopyFrom(main);
        cam.depth = main.depth + 1f;
        Vector3 centre = Animal.transform.position + Vector3.up * 1.5f;
        Vector3 dir = Quaternion.AngleAxis((float)azimuth, Vector3.up) *
                      Vector3.ProjectOnPlane(Animal.transform.forward, Vector3.up).normalized;
        Vector3 offset = Quaternion.AngleAxis(-(float)elevation, Vector3.Cross(Vector3.up, dir)) * dir;
        go.transform.position = centre + offset * (float)metres;
        go.transform.LookAt(centre);
        string freeCamOnAsksvinResult = "free camera at " + go.transform.position.ToString("0.0");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinTowTestHooks.FreeCamOnAsksvin: returns {freeCamOnAsksvinResult} (line 46)");
        }

        return freeCamOnAsksvinResult;
    }

    /// <summary>
    ///     Where the saddle really sits on the Asksvin, in the Asksvin's own space (x right, y up, z forward): centre,
    ///     size and the pitch of its up axis, for every renderer of the saddle. T-009i fit check.
    /// </summary>
    [TestHook("GunPowdered.asksvinSaddleFit")]
    private static string SaddleFit()
    {
        string answer = "no Asksvin";
        if (Animal != null)
        {
            string parts = string.Join("; ", Animal.GetComponentsInChildren<Renderer>(true).Where(IsAnimalPart)
                .Select(PartLine));
            SkinnedMeshRenderer saddle = Animal.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .LastOrDefault(s => s.name == "Sadel");
            answer = parts + (saddle != null ? BakedSaddle(saddle) : " no saddle renderer");
        }

        ModLog.Info("AsksvinTowTestHooks: saddle fit - " + answer);
        return answer;
    }

    private static bool IsAnimalPart(Renderer r)
    {
        bool part = r is not ParticleSystemRenderer &&
                    !r.GetComponentsInParent<Transform>(true).Any(t => t.name == "gp_harness_model");
        ModLog.Verbose($"AsksvinTowTestHooks.IsAnimalPart: {r.name}, returns {part}");
        return part;
    }

    private static string PartLine(Renderer r)
    {
        Transform a = Animal.transform;
        string parent = r.transform.parent != null ? r.transform.parent.name : "";
        string line =
            $"{r.transform.name}/{parent}: bounds centre {a.InverseTransformPoint(r.bounds.center):0.00} world size " +
                      $"{r.bounds.size:0.00}, origin {a.InverseTransformPoint(r.transform.position):0.00}, up " +
                      $"{a.InverseTransformDirection(r.transform.up):0.00}";
        ModLog.Verbose($"AsksvinTowTestHooks.PartLine: returns {line}");
        return line;
    }

    /// <summary>The saddle's real shape now: its box, and its half width and top at some places along the
    /// animal.</summary>
    private static string BakedSaddle(SkinnedMeshRenderer saddle)
    {
        var baked = new Mesh();
        saddle.BakeMesh(baked, true);
        Matrix4x4 toAnimal = Animal.transform.worldToLocalMatrix *
                             Matrix4x4.TRS(saddle.transform.position, saddle.transform.rotation, Vector3.one);
        List<Vector3> points = baked.vertices.Select(v => toAnimal.MultiplyPoint3x4(v)).ToList();
        Object.Destroy(baked);
        Vector3 low = points.Aggregate(Vector3.positiveInfinity, Vector3.Min);
        Vector3 high = points.Aggregate(Vector3.negativeInfinity, Vector3.Max);
        var places = new[] { -1.25f, -1.1f, -0.9f, -0.6f, -0.3f, -0.1f };
        string along = string.Join(";", places.Select(z =>
        {
            List<Vector3> there = points.FindAll(p => Mathf.Abs(p.z - z) < SameZ);
            float half = there.Select(p => Mathf.Abs(p.x)).DefaultIfEmpty(0f).Max();
            return $" z {z:0.00} -> x {half:0.00} y {there.Select(p => p.y).DefaultIfEmpty(0f).Max():0.00}";
        }));
        string answer =
            $" BAKED saddle in Asksvin space: min {low:0.00} max {high:0.00}; half-width / top by z:{along}";
        ModLog.Verbose($"AsksvinTowTestHooks.BakedSaddle: {points.Count} points, returns {answer}");
        return answer;
    }

    /// <summary>
    ///     Spawns a tame Asksvin (no saddle) in line behind the placed cannon's trail, its tow hook about 1 m from the
    ///     tow ring, facing away. Returns "asksvin at ...".
    /// </summary>
    [TestHook("GunPowdered.asksvinSpawn")]
    private static string Spawn()
    {
        if (RuleLog.Due("AsksvinTowTestHooks.Spawn", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTowTestHooks.Spawn", RuleLog.StatusSeconds, "AsksvinTowTestHooks.Spawn()");
        }

        GameObject cannon = MobileCannonTestHooks.Cannon;
        MobileCannonTow tow = cannon != null ? cannon.GetComponent<MobileCannonTow>() : null;
        GameObject prefab = ZNetScene.instance != null
            ? ZNetScene.instance.GetPrefab(AsksvinHarness.AnimalPrefab)
            : null;
        if (tow == null || tow.Ring == null || prefab == null)
        {
            if (RuleLog.Due("AsksvinTowTestHooks.Spawn:104", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinTowTestHooks.Spawn:104", RuleLog.StatusSeconds,
                    "AsksvinTowTestHooks.Spawn: returns \"no cannon or no Asksvin prefab\" because tow == null || " +
                        "tow.Ring == null || prefab == null (line 104)");
            }

            return "no cannon or no Asksvin prefab";
        }

        Vector3 dir = Vector3.ProjectOnPlane(cannon.transform.forward, Vector3.up).normalized;
        Vector3
            at = tow.Ring.position +
                 dir * (-AsksvinHarness.HookLocal.z +
                        // hook 1.5 m from the ring (body 5 m, inside the 6 m hitch range; 2.5 put the body at 6.0 m:
                        // refused, a9dmg2)
                        1.5f);
        float h;
        if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(at, out h))
        {
            at.y = h + StandHeight;
        }

        _driveTo = null; // a failed slope test must not steer the next Asksvin
        Animal = Object.Instantiate(prefab, at, Quaternion.LookRotation(dir));
        Character c = Animal.GetComponent<Character>();
        if (c != null)
        {
            c.SetTamed(true);
        }

        Animal.AddComponent<AsksvinSpeedProbe>();
        string spawn = "asksvin at " + at.ToString("0.0") + ", tamed " + (c != null && c.IsTamed()) +
                       ", harness state " + (Animal.GetComponent<AsksvinHarness>() != null);
        if (RuleLog.Due("AsksvinTowTestHooks.Spawn:114", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTowTestHooks.Spawn:114", RuleLog.StatusSeconds,
                $"AsksvinTowTestHooks.Spawn: returns {spawn} (line 114)");
        }

        return spawn;
    }

    /// <summary>
    ///     Puts the game's saddle on the spawned Asksvin (the owner's ZDO flag and the SetSaddle RPC, as
    ///     Tameable.RPC_AddSaddle does). Returns "saddled True".
    /// </summary>
    [TestHook("GunPowdered.asksvinSaddle")]
    private static string Saddle()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("AsksvinTowTestHooks.Saddle()");
        }

        ZNetView nview = Animal != null ? Animal.GetComponent<ZNetView>() : null;
        if (nview == null || !nview.IsValid())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "AsksvinTowTestHooks.Saddle: returns \"no asksvin\" because nview == null || !nview.IsValid() " +
                        "(line 123)");
            }

            return "no asksvin";
        }

        nview.GetZDO().Set(ZDOVars.s_haveSaddleHash, true);
        nview.InvokeRPC(ZNetView.Everybody, "SetSaddle", true);
        string saddleResult = "saddled " + nview.GetZDO().GetBool(ZDOVars.s_haveSaddleHash);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinTowTestHooks.Saddle: returns {saddleResult} (line 126)");
        }

        return saddleResult;
    }

    /// <summary>
    ///     Uses the Asksvin Harness from the local player's inventory on the spawned Asksvin (Tameable.UseItem).
    ///     Returns "harnessed H, harness items N".
    /// </summary>
    [TestHook("GunPowdered.asksvinHarnessOn")]
    private static string HarnessOn()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("AsksvinTowTestHooks.HarnessOn()");
        }

        Player p = Player.m_localPlayer;
        Tameable t = Animal != null ? Animal.GetComponent<Tameable>() : null;
        if (p == null || t == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "AsksvinTowTestHooks.HarnessOn: returns \"no player or no asksvin\" because p == null || t == " +
                        "null (line 136)");
            }

            return "no player or no asksvin";
        }

        ItemDrop.ItemData item = null;
        foreach (ItemDrop.ItemData i in p.GetInventory().GetAllItems())
        {
            if (i.m_dropPrefab != null && i.m_dropPrefab.name == GunPowderedPrefabs.AsksvinHarness)
            {
                item = i;
            }
        }

        if (item == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "AsksvinTowTestHooks.HarnessOn: returns \"no harness in the inventory\" because item == null " +
                        "(line 140)");
            }

            return "no harness in the inventory";
        }

        t.UseItem(p, item);
        string harnessOn = State();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinTowTestHooks.HarnessOn: returns {harnessOn} (line 142)");
        }

        return harnessOn;
    }

    /// <summary>"harnessed H, harness items N".</summary>
    [TestHook("GunPowdered.asksvinHarnessState")]
    private static string State()
    {
        if (RuleLog.Due("AsksvinTowTestHooks.State", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTowTestHooks.State", RuleLog.StatusSeconds, "AsksvinTowTestHooks.State()");
        }

        AsksvinHarness h = Animal != null ? Animal.GetComponent<AsksvinHarness>() : null;
        int items = 0;
        if (Player.m_localPlayer != null)
        {
            foreach (ItemDrop.ItemData i in Player.m_localPlayer.GetInventory().GetAllItems())
            {
                if (i.m_dropPrefab != null && i.m_dropPrefab.name == GunPowderedPrefabs.AsksvinHarness)
                {
                    items += i.m_stack;
                }
            }
        }

        string stateResult = "harnessed " + (h != null && h.Harnessed) + ", harness items " + items;
        if (RuleLog.Due("AsksvinTowTestHooks.State:155", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTowTestHooks.State:155", RuleLog.StatusSeconds,
                $"AsksvinTowTestHooks.State: returns {stateResult} (line 155)");
        }

        return stateResult;
    }

    /// <summary>Presses E on the placed cannon's tow ring as the local player. Returns "hitch True/False".</summary>
    [TestHook("GunPowdered.mobileCannonHitch")]
    private static string Hitch()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("AsksvinTowTestHooks.Hitch()");
        }

        Player p = Player.m_localPlayer;
        GameObject cannon = MobileCannonTestHooks.Cannon;
        MobileCannonTow tow = cannon != null ? cannon.GetComponent<MobileCannonTow>() : null;
        if (p == null || tow == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "AsksvinTowTestHooks.Hitch: returns \"no player or no cannon\" because p == null || tow == null " +
                        "(line 166)");
            }

            return "no player or no cannon";
        }

        CannonStart = cannon.transform.position;
        tow.ResetTiltStats();
        string hitchResult = "hitch " + tow.Use(p);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinTowTestHooks.Hitch: returns {hitchResult} (line 169)");
        }

        return hitchResult;
    }

    /// <summary>"towed T, joint J, model M, moved D m, max speed S m/s (asksvin A), gap G m, upright U".</summary>
    [TestHook("GunPowdered.mobileCannonTowState")]
    private static string TowState()
    {
        GameObject cannon = MobileCannonTestHooks.Cannon;
        MobileCannonTow tow = cannon != null ? cannon.GetComponent<MobileCannonTow>() : null;
        if (tow == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("AsksvinTowTestHooks.TowState: returns \"no cannon\" because tow == null (line 178)");
            }

            return "no cannon";
        }

        AsksvinHarness h = Animal != null ? Animal.GetComponent<AsksvinHarness>() : null;
        float moved = Vector3.Distance(Flat(cannon.transform.position), Flat(CannonStart));
        string gap = h != null && tow.Ring != null
            ? Vector3.Distance(tow.Ring.position, h.transform.TransformPoint(tow.HookNow)).ToString("0.00")
            : "?";
        string places = Animal != null ? ", asksvin at " + Animal.transform.position.ToString("0.0") : "";
        places += Player.m_localPlayer != null
            ? ", player at " + Player.m_localPlayer.transform.position.ToString("0.0")
            : "";
        string s = "towed " + tow.Towed + ", joint " + tow.Jointed + ", model " + (h != null && h.ModelShown) +
                   ", moved " + moved.ToString("0.0") + " m, max speed "
                   + tow.MaxSpeedSeen.ToString("0.0") + " m/s (asksvin " + tow.AnimalMaxSpeed.ToString("0.0") +
                   "), gap " +
                   gap + " m, upright " + (cannon.transform.up.y > 0.7f) + ", tilt max roll " +
                   tow.MaxRollSeen.ToString("0") + " pitch " + tow.MaxPitchSeen.ToString("0") + " spin " +
                   tow.MaxSpinSeen.ToString("0.0") + ", holds " + tow.Holds + ", flips " + tow.Flips + ", dodges " +
                   tow.Dodges + ", slip cuts " + tow.Slips + " (max relative " + tow.MaxSlipSeen.ToString("0.0") +
                   " m/s), cannon at " + cannon.transform.position.ToString("0.0") +
                   places;
        ModLog.Info("AsksvinTowTestHooks: " + s + "; " + tow.ClevisReport(Animal != null ? Animal.transform : null));
        return s;
    }
}

/// <summary>Test only: the top horizontal speed of the lab's Asksvin.</summary>
internal sealed class AsksvinSpeedProbe : MonoBehaviour
{
    private const double ProbeLogSeconds = 10d;

    internal float Top;
    private Rigidbody _body;

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        if (_body != null)
        {
            Top = Mathf.Max(Top, Vector3.ProjectOnPlane(_body.linearVelocity, Vector3.up).magnitude);
        }

        ModLog.Every("asksvin-probe-" + GetInstanceID(), ProbeLogSeconds, "AsksvinSpeedProbe: top "
            + Top.ToString("0.0") + " m/s");
    }
}
