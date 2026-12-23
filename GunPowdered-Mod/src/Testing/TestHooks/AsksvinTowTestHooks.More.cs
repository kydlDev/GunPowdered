// AsksvinTowTestHooks.More.cs - Asksvin tow test hooks, second half (G04 split)

using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Infrastructure;
using GunPowdered.Integrations.HarmonyPatches;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>Asksvin tow test hooks, second half (G04 split).</summary>
internal static partial class AsksvinTowTestHooks
{
    private const float AboveCliff = 5f;

    private static Vector3? _driveTo;

    /// <summary>Removes the spawned Asksvin (and its harness flag with it). Returns "removed".</summary>
    [TestHook("GunPowdered.asksvinRemove")]
    private static string Remove()
    {
        if (RuleLog.Due("AsksvinTowTestHooks.Remove", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTowTestHooks.Remove", RuleLog.StatusSeconds, "AsksvinTowTestHooks.Remove()");
        }

        if (Animal == null)
        {
            return "nothing to remove";
        }

        ZNetView nview = Animal.GetComponent<ZNetView>();
        if (nview != null && nview.IsValid())
        {
            nview.Destroy();
        }
        else
        {
            Object.Destroy(Animal);
        }

        Animal = null;
        _driveTo = null;
        if (RuleLog.Due("AsksvinTowTestHooks.Remove:242", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTowTestHooks.Remove:242", RuleLog.StatusSeconds,
                "AsksvinTowTestHooks.Remove: returns \"removed\" (line 242)");
        }

        return "removed";
    }

    /// <summary>
    ///     Puts the local player beside the spawned Asksvin and mounts it through the game's saddle (Sadle.Interact).
    ///     Returns "riding True/False".
    /// </summary>
    [TestHook("GunPowdered.asksvinMount")]
    private static string Mount()
    {
        if (RuleLog.Due("AsksvinTowTestHooks.Mount", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTowTestHooks.Mount", RuleLog.StatusSeconds, "AsksvinTowTestHooks.Mount()");
        }

        Player p = Player.m_localPlayer;
        Sadle sadle = Animal != null ? Animal.GetComponentInChildren<Sadle>(true) : null;
        if (p == null || sadle == null)
        {
            if (RuleLog.Due("AsksvinTowTestHooks.Mount:252", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinTowTestHooks.Mount:252", RuleLog.StatusSeconds,
                    "AsksvinTowTestHooks.Mount: returns \"no player or no saddle\" because p == null || sadle == " +
                        "null (line 252)");
            }

            return "no player or no saddle";
        }

        Vector3 at = Animal.transform.position + Animal.transform.right * 1.8f;
        Rigidbody body = p.GetComponent<Rigidbody>();
        p.transform.position = at;
        if (body != null)
        {
            body.position = at;
            body.linearVelocity = Vector3.zero;
        }

        sadle.Interact(p, false, false);
        string mount = "riding " + p.IsRiding();
        if (RuleLog.Due("AsksvinTowTestHooks.Mount:262", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTowTestHooks.Mount:262", RuleLog.StatusSeconds,
                $"AsksvinTowTestHooks.Mount: returns {mount} (line 262)");
        }

        return mount;
    }

    /// <summary>
    ///     Gives the ridden Asksvin the rider's controls through the game's own Sadle.ApplyControlls, straight away
    ///     from the cannon: "run" (the saddle keeps running until the animal's stamina is gone) or "stop". Returns the
    ///     control sent.
    /// </summary>
    [TestHook("GunPowdered.asksvinRide")]
    private static string Ride(string how)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinTowTestHooks.Ride(how={how})");
        }

        Player p = Player.m_localPlayer;
        Sadle sadle = Animal != null ? Animal.GetComponentInChildren<Sadle>(true) : null;
        GameObject cannon = MobileCannonTestHooks.Cannon;
        if (p == null || sadle == null || cannon == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "AsksvinTowTestHooks.Ride: returns \"no player, saddle or cannon\" because p == null || sadle == " +
                        "null || cannon == null (line 276)");
            }

            return "no player, saddle or cannon";
        }

        Vector3 away = Vector3.ProjectOnPlane(Animal.transform.position - cannon.transform.position, Vector3.up)
            .normalized;
        bool run = how == "run",
            walk = how == "walk"; // walk: D-144 tests line the cannon up behind the Asksvin before backing
        if (run)
        {
            CannonStart = cannon.transform.position;
        }

        AsksvinSpeedProbe probe = Animal.GetComponent<AsksvinSpeedProbe>();
        if (probe != null && run)
        {
            probe.Top = 0f;
        }

        sadle.ApplyControlls(run || walk ? Vector3.forward : Vector3.back, away, run, false, false);
        string ride = how + " sent, riding " + p.IsRiding();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinTowTestHooks.Ride: returns {ride} (line 283)");
        }

        return ride;
    }

    /// <summary>Gets the local player off the Asksvin. Returns "riding False".</summary>
    [TestHook("GunPowdered.asksvinDismount")]
    private static string Dismount()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("AsksvinTowTestHooks.Dismount()");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("AsksvinTowTestHooks.Dismount: returns \"no player\" because p == null (line 292)");
            }

            return "no player";
        }

        p.StopDoodadControl(); // the game's own way off a saddle (it also ends the attach)
        p.AttachStop();
        string dismount = "riding " + p.IsRiding();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinTowTestHooks.Dismount: returns {dismount} (line 295)");
        }

        return dismount;
    }

    /// <summary>The spawned Asksvin's top speed since the last run order (m/s, horizontal): "asksvin top S
    /// m/s".</summary>
    [TestHook("GunPowdered.asksvinTopSpeed")]
    private static string TopSpeed()
    {
        AsksvinSpeedProbe probe = Animal != null ? Animal.GetComponent<AsksvinSpeedProbe>() : null;
        string s = probe == null ? "no asksvin" : "asksvin top " + probe.Top.ToString("0.0") + " m/s";
        ModLog.Info("AsksvinTowTestHooks: " + s);
        return s;
    }

    /// <summary>
    ///     After a relog: takes the Asksvin nearest to the local player (within 40 m) as the lab's Asksvin. Returns
    ///     "found at D m" or "none".
    /// </summary>
    [TestHook("GunPowdered.asksvinFind")]
    private static string Find()
    {
        if (RuleLog.Due("AsksvinTowTestHooks.Find", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTowTestHooks.Find", RuleLog.StatusSeconds, "AsksvinTowTestHooks.Find()");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.Due("AsksvinTowTestHooks.Find:314", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinTowTestHooks.Find:314", RuleLog.StatusSeconds,
                    "AsksvinTowTestHooks.Find: returns \"no player\" because p == null (line 314)");
            }

            return "no player";
        }

        GameObject best = null;
        float bestDist = 40f;
        foreach (AsksvinHarness h in Object.FindObjectsByType<AsksvinHarness>(FindObjectsSortMode.None))
        {
            float d = Vector3.Distance(h.transform.position, p.transform.position);
            if (d < bestDist)
            {
                best = h.gameObject;
                bestDist = d;
            }
        }

        _driveTo = null;
        Animal = best;
        string find = best == null ? "none" : "found at " + bestDist.ToString("0") + " m";
        if (RuleLog.Due("AsksvinTowTestHooks.Find:324", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinTowTestHooks.Find:324", RuleLog.StatusSeconds,
                $"AsksvinTowTestHooks.Find: returns {find} (line 324)");
        }

        return find;
    }

    /// <summary>
    ///     Two-client diagnostics: "cannon owner C, animal owner A, me M, cannon is X, animal is Y" (X/Y = mine /
    ///     Bjornita's / other / none) plus every peer's uid and reference position and its distance to the animal (the
    ///     server takes back objects whose owner's reference position is not near them). Logged.
    /// </summary>
    [TestHook("GunPowdered.mobileCannonOwners")]
    private static string Owners()
    {
        GameObject cannon = MobileCannonTestHooks.Cannon;
        ZNetView cv = cannon != null ? cannon.GetComponent<ZNetView>() : null;
        ZNetView av = Animal != null ? Animal.GetComponent<ZNetView>() : null;
        long me = ZDOMan.GetSessionID();
        long c = cv != null && cv.IsValid() ? cv.GetZDO().GetOwner() : 0L;
        long a = av != null && av.IsValid() ? av.GetZDO().GetOwner() : 0L;
        string s = "cannon owner " + c + ", animal owner " + a + ", me " + me + ", cannon is " + Who(c, me) +
                   ", animal is " + Who(a, me);
        if (ZNet.instance != null)
        {
            foreach (ZNetPeer peer in ZNet.instance.GetPeers())
            {
                s += "; peer " + peer.m_playerName + " uid " + peer.m_uid + " ref " + peer.GetRefPos().ToString("0") +
                     (Animal != null
                         ? " (" + Vector3.Distance(peer.GetRefPos(), Animal.transform.position).ToString("0") +
                           " m from the animal)"
                         : "");
            }
        }

        AsksvinHarness h = Animal != null ? Animal.GetComponent<AsksvinHarness>() : null;
        if (h != null)
        {
            s += "; " + h.SkinReport();
        }

        ModLog.Info("AsksvinTowTestHooks: " + s);
        return s;
    }

    private static string Who(long owner, long me)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinTowTestHooks.Who(owner={owner}, me={me})");
        }

        if (owner == 0L)
        {
            return "none";
        }

        if (owner == me)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("AsksvinTowTestHooks.Who: returns \"mine\" because owner == me (line 353)");
            }

            return "mine";
        }

        if (ZNet.instance != null)
        {
            foreach (ZNetPeer peer in ZNet.instance.GetPeers())
            {
                if (peer.m_uid == owner)
                {
                    string who = peer.m_playerName.Contains("Player2") || peer.m_playerName.Contains("Bjornita")
                        ? "Bjornita's"
                        : peer.m_playerName + "'s";
                    if (RuleLog.IsOn())
                    {
                        ModLog.Verbose(
                            $"AsksvinTowTestHooks.Who: returns {who} because peer.m_uid == owner (line 356)");
                    }

                    return who;
                }
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose("AsksvinTowTestHooks.Who: returns \"other\" (line 357)");
        }

        return "other";
    }

    /// <summary>
    ///     Sends the towing Asksvin to a world point (x, z) on the ground: the player, its follow target, goes there.
    ///     "top" / "foot" variants are the cliff's. Returns "going to (x, z), ground y".
    /// </summary>
    [TestHook("GunPowdered.asksvinFollowTo")]
    private static string FollowTo(double x, double z)
    {
        Player p = Player.m_localPlayer;
        MonsterAI ai = Animal != null ? Animal.GetComponent<MonsterAI>() : null;
        if (p == null || ai == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "AsksvinTowTestHooks.FollowTo: returns \"no player or no asksvin\" because p == null || ai == " +
                        "null (line 367)");
            }

            return "no player or no asksvin";
        }

        var at = new Vector3((float)x, 0f, (float)z);
        at.y = TowGroundTestHooks.GroundY(new Vector3(at.x, TowGroundTestHooks.MountainCliffTop.y + AboveCliff, at.z));
        Rigidbody body = p.GetComponent<Rigidbody>();
        p.transform.position = at;
        if (body != null)
        {
            body.position = at;
            body.linearVelocity = Vector3.zero;
        }

        GameObject cannon = MobileCannonTestHooks.Cannon;
        if (cannon != null)
        {
            CannonStart = cannon.transform.position;
        }

        ai.SetFollowTarget(p.gameObject);
        string s = "going to (" + x.ToString("0") + ", " + z.ToString("0") + "), ground y " + at.y.ToString("0.0");
        ModLog.Info("AsksvinTowTestHooks: " + s + ", asksvin at " + Animal.transform.position.ToString("0.0"));
        return s;
    }

    /// <summary>
    ///     Like asksvinFollowTo, but the Asksvin runs a straight line to (x, z) instead of asking the pathfinder: on
    ///     the template's 39 degree cliff the pathfinder found no way at all in two of three runs (it stood still) and
    ///     a long diagonal in the third (a9cliffrep, a9g16g). A rider steers straight too. Test-only: the MonsterAI
    ///     patch (Integrations/Harmony/AsksvinTestDrivePatch) is applied on the first call and does nothing without a
    ///     drive. Returns "driving to (x, z), ground y".
    /// </summary>
    [TestHook("GunPowdered.asksvinDriveTo")]
    private static string DriveTo(double x, double z)
    {
        string s = FollowTo(x, z);
        if (s.StartsWith("no "))
        {
            string driveTo = s;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"AsksvinTowTestHooks.DriveTo: returns {driveTo} because s.StartsWith(\"no \") (line 391)");
            }

            return driveTo;
        }

        AsksvinTestDrivePatch.Apply(DriveTarget);
        _driveTo = Player.m_localPlayer.transform.position;
        ModLog.Info("AsksvinTowTestHooks: straight drive to " + _driveTo.Value.ToString("0.0"));
        return s.Replace("going to", "driving to");
    }

    /// <summary>Ends a drive (cleanArena-safe; the patch stays but idles).</summary>
    [TestHook("GunPowdered.asksvinDriveStop")]
    private static string DriveStop()
    {
        _driveTo = null;
        return "drive stopped";
    }

    /// <summary>
    ///     Where the drive steers this creature: the drive target for the lab's Asksvin during a drive, else null (the
    ///     game's AI runs).
    /// </summary>
    private static Vector3? DriveTarget(MonsterAI ai)
    {
        bool mine = Animal != null && ai != null && ai.gameObject == Animal;
        return mine ? _driveTo : null;
    }

    /// <summary>
    ///     Tames the Asksvin that asksvinFind took (one the lab spawned, so that it can be a lab target for the second
    ///     client). Returns "tamed True".
    /// </summary>
    [TestHook("GunPowdered.asksvinTame")]
    private static string Tame()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("AsksvinTowTestHooks.Tame()");
        }

        Character c = Animal != null ? Animal.GetComponent<Character>() : null;
        if (c == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("AsksvinTowTestHooks.Tame: returns \"no asksvin\" because c == null (line 411)");
            }

            return "no asksvin";
        }

        c.SetTamed(true);
        string tame = "tamed " + c.IsTamed();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinTowTestHooks.Tame: returns {tame} (line 413)");
        }

        return tame;
    }

    internal static Vector3 Flat(Vector3 v)
    {
        return new Vector3(v.x, 0f, v.z);
    }
}
