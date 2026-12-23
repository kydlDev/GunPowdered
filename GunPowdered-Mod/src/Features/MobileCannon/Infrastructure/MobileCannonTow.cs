// MobileCannonTow.cs - Towing one Mobile Cannon behind a harnessed Asksvin (D-063, D-116). The towing animal ...

using System.Text;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     Towing one Mobile Cannon behind a harnessed Asksvin (D-063, D-116). The towing animal is a ZDO value of the
///     cannon (gp_mc_tow), so every client knows it. The joint (like the cart's own, from the cannon's tow ring to the
///     hook behind the tail) lives only on the client that owns the Asksvin: the cannon's owner hands the cannon over
///     to that client, so animal and cannon are simulated together, ridden or following. Unhitched when the animal
///     dies, disappears or loses its harness, when the joint breaks, or with E on the tow ring.
/// </summary>
internal sealed partial class MobileCannonTow : MonoBehaviour
{
    internal const string
        // the towing Asksvin's harness key (AsksvinHarness.TowKey), not a ZDOID: ZDOIDs change on world load
        KeyTow = "gp_mc_towkey";

    private const string RpcHitch = "GP_MC_Hitch", RpcUnhitch = "GP_MC_Unhitch", RingName = "gp_towring";
    private ConfigurableJoint _joint;
    private float _lostSince = -1f, _nextSearch;
    private Character _massOn;

    private ZNetView _nview;
    private Vagon _vagon;

    internal bool IsValid => _nview != null && _nview.IsValid();

    internal bool Towed => IsValid && _nview.GetZDO().GetLong(KeyTow) != 0L;

    internal bool Jointed => _joint != null;

    internal Transform Ring { get; private set; }

    internal AsksvinHarness Animal { get; private set; }

    /// <summary>Fastest the cannon moved while hitched here (m/s, horizontal), for the lab.</summary>
    internal float MaxSpeedSeen { get; private set; }

    /// <summary>Fastest the towing Asksvin moved meanwhile (m/s, horizontal), for the lab: the cannon should keep up
    /// with it.</summary>
    internal float AnimalMaxSpeed { get; private set; }

    private void Awake()
    {
        _nview = GetComponent<ZNetView>();
        _vagon = GetComponent<Vagon>();
        Transform point = _vagon != null && _vagon.m_attachPoint != null ? FindPoint() : null;
        if (point != null)
        {
            var go = new GameObject(RingName);
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            go.transform.position = point.position;
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(0.3f, 0.3f, 0.3f);
            go.AddComponent<MobileCannonTowRing>().Tow = this;
            Ring = go.transform;
        }

        if (IsValid)
        {
            _nview.Register<ZDOID>(RpcHitch, RPC_Hitch); // the animal's current ZDOID; the owner stores its harness key
            _nview.Register(RpcUnhitch, RPC_Unhitch);
        }

        ModLog.Verbose("MobileCannonTow: " + name + " tow ring " + (Ring != null) + ", towed " + Towed);
    }

    private void Update()
    {
        if (!IsValid)
        {
            if (RuleLog.Due("MobileCannonTow.Update:198", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.Update:198", RuleLog.StatusSeconds,
                    $"MobileCannonTow.Update: returns because !IsValid (line 198) - tick " +
                        $"{System.Environment.TickCount}");
            }

            return;
        }

        long key = _nview.GetZDO().GetLong(KeyTow);
        if (key == 0L)
        {
            if (_joint != null)
            {
                DropJoint();
            }

            Animal = null;
            if (RuleLog.Due("MobileCannonTow.Update:204", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.Update:204", RuleLog.StatusSeconds,
                    $"MobileCannonTow.Update: returns (line 204) - tick {System.Environment.TickCount}");
            }

            return;
        }

        if ((Animal == null || Animal.TowKey != key) && Time.time >= _nextSearch)
        {
            _nextSearch = Time.time + 0.5f; // searching all characters is cheap, but not every frame
            var found = AsksvinHarness.WithKey(key);
            if (found != Animal && _joint != null)
            {
                DropJoint();
            }

            Animal = found;
        }

        if (Animal != null && Animal.TowKey != key)
        {
            Animal = null;
        }

        if (Animal != null)
        {
            Animal.ShowHitched(Ring);
        }

        LogOwners();
        if (!_nview.IsOwner() && Animal != null && Animal.View != null && Animal.View.IsValid()
            && AsksvinTowRules.OwnerMove(ZDOMan.GetSessionID(), _nview.GetZDO().GetOwner(),
                Animal.View.GetZDO().GetOwner()) == "pull")
        {
            // this client moves the animal: it takes the cannon too, also when the client that had it never hands it
            // back (left, lagging, a lab puppet)
            _nview.ClaimOwnership();
            ModLog.Info("MobileCannonTow: " + name + " taken over from " + _lastCannonOwner +
                        " because this client owns the towing animal");
        }

        if (!_nview.IsOwner())
        {
            if (_joint != null)
            {
                DropJoint();
            }

            if (RuleLog.Due("MobileCannonTow.Update:226", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.Update:226", RuleLog.StatusSeconds,
                    $"MobileCannonTow.Update: returns (line 226) - tick {System.Environment.TickCount}");
            }

            return;
        }

        OwnerTick();

        if (RuleLog.IsOn())
        {
            ModLog.Every("mc-tow-" + GetInstanceID(), 5d,
                "MobileCannonTow: " + name + " towed by key " + key +
                (Animal != null ? " (" + Animal.name + ")" : " (not loaded)") + ", joint " + (_joint != null)
                    + ", speed " +
                Speed().ToString("0.0") + " m/s");
        }
    }

    private Transform FindPoint()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTow.FindPoint - tick {System.Environment.TickCount}");
        }

        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == MobileCannonSetup.TrailName)
            {
                if (RuleLog.Due("MobileCannonTow.FindPoint:1", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MobileCannonTow.FindPoint:1", RuleLog.StatusSeconds,
                        $"MobileCannonTow.FindPoint: returns {RuleLog.Shown(t)} because t.name == " +
                            $"MobileCannonSetup.TrailName");
                }

                return t;
            }
        }

        Transform findPoint = _vagon.m_attachPoint;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTow.FindPoint: returns {findPoint} (line 72)");
        }

        return findPoint;
    }

    /// <summary>
    ///     E on the tow ring: unhitches a towed cannon, else hitches it to the nearest harnessed Asksvin. Expected
    ///     outcome: true when a request was sent.
    /// </summary>
    internal bool Use(Player p)
    {
        if (p == null || !IsValid)
        {
            if (RuleLog.Due("MobileCannonTow.Use:78", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.Use:78", RuleLog.StatusSeconds,
                    $"MobileCannonTow.Use: returns false because p == null || !IsValid (line 78) - " +
                        $"p={RuleLog.Shown(p)}");
            }

            return false;
        }

        if (Towed)
        {
            _nview.InvokeRPC(RpcUnhitch);
            p.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_unhitched"));
            if (RuleLog.Due("MobileCannonTow.Use:83", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.Use:83", RuleLog.StatusSeconds,
                    $"MobileCannonTow.Use: returns true (line 83) - p={RuleLog.Shown(p)}");
            }

            return true;
        }

        AsksvinHarness near = Nearest();
        string why = AsksvinTowRules.WhyNotHitch(false, _vagon != null && _vagon.IsAttached(), near != null, Range());
        if (why != null)
        {
            p.Message(MessageHud.MessageType.Center, why);
            ModLog.Decision("mobile cannon hitch", "refused", why + "; " + Candidates());
            return false;
        }

        _nview.InvokeRPC(RpcHitch, near.View.GetZDO().m_uid);
        p.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_hitched", near.Animal.GetHoverName()));
        if (RuleLog.Due("MobileCannonTow.Use:95", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.Use:95", RuleLog.StatusSeconds,
                $"MobileCannonTow.Use: returns true (line 95) - p={RuleLog.Shown(p)}");
        }

        return true;
    }

    private AsksvinHarness Nearest()
    {
        if (RuleLog.Due("MobileCannonTow.Nearest", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.Nearest", RuleLog.StatusSeconds,
                $"MobileCannonTow.Nearest - tick {System.Environment.TickCount}");
        }

        AsksvinHarness best = null;
        float bestDist = -1f;
        foreach (Character c in Character.GetAllCharacters())
        {
            AsksvinHarness h = c != null ? c.GetComponent<AsksvinHarness>() : null;
            if (h == null || !h.Harnessed || !c.IsTamed() || c.IsDead())
            {
                if (RuleLog.Due("MobileCannonTow.Nearest:106", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MobileCannonTow.Nearest:106", RuleLog.StatusSeconds,
                        "MobileCannonTow.Nearest: skips to the next item (continue) because h == null || " +
                            "!h.Harnessed || !c.IsTamed() || c.IsDead() (line 106)");
                }

                continue;
            }

            // the nearer of the hook behind the tail and the body: the player need not line the tail up, the cannon
            // snaps behind it
            float d = Mathf.Min(Vector3.Distance(Ring.position, c.transform.TransformPoint(AsksvinHarness.HookLocal)),
                Vector3.Distance(Ring.position, c.transform.position));
            if (AsksvinTowRules.Nearer(d, bestDist, Range()))
            {
                best = h;
                bestDist = d;
            }
        }

        AsksvinHarness nearestResult = best;
        if (RuleLog.Due("MobileCannonTow.Nearest:111", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.Nearest:111", RuleLog.StatusSeconds,
                $"MobileCannonTow.Nearest: returns {nearestResult} (line 111)");
        }

        return nearestResult;
    }

    /// <summary>
    ///     Diagnostics for a refused hitch: every Asksvin loaded here with its harness / tame / dead state and its hook
    ///     and body distance from the tow ring.
    /// </summary>
    private string Candidates()
    {
        if (RuleLog.Due("MobileCannonTow.Candidates", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.Candidates", RuleLog.StatusSeconds,
                $"MobileCannonTow.Candidates - tick {System.Environment.TickCount}");
        }

        var sb = new StringBuilder("ring at " + (Ring != null ? Ring.position.ToString("0.0") : "?") + ", cart held " +
                                   (_vagon != null && _vagon.IsAttached()));
        foreach (Character c in Character.GetAllCharacters())
        {
            AsksvinHarness h = c != null ? c.GetComponent<AsksvinHarness>() : null;
            if (h == null || Ring == null)
            {
                if (RuleLog.Due("MobileCannonTow.Candidates:122", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MobileCannonTow.Candidates:122", RuleLog.StatusSeconds,
                        "MobileCannonTow.Candidates: skips to the next item (continue) because h == null || _ring == " +
                            "null (line 122)");
                }

                continue;
            }

            sb.Append("; " + c.name + " harnessed " + h.Harnessed + " tamed " + c.IsTamed() + " dead " + c.IsDead() +
                      " hook " + Vector3.Distance(Ring.position, c.transform.TransformPoint(AsksvinHarness.HookLocal))
                          .ToString("0.0")
                      + " m body " + Vector3.Distance(Ring.position, c.transform.position).ToString("0.0") + " m up " +
                      c.transform.up.y.ToString("0.00"));
        }

        string candidates = sb.ToString();
        if (RuleLog.Due("MobileCannonTow.Candidates:126", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.Candidates:126", RuleLog.StatusSeconds,
                $"MobileCannonTow.Candidates: returns {candidates} (line 126)");
        }

        return candidates;
    }

    private static float Range()
    {
        float rangeResult = ModSettings.MobileCannonHitchRange.Value;
        if (RuleLog.Due("MobileCannonTow.Range:2", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.Range:2", RuleLog.StatusSeconds,
                $"MobileCannonTow.Range: returns {RuleLog.Shown(rangeResult)}");
        }

        return rangeResult;
    }

    private void RPC_Hitch(long sender, ZDOID animal)
    {
        if (!_nview.IsOwner() || Towed)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"MobileCannonTow.RPC_Hitch: returns because !_nview.IsOwner() || Towed (line 133) - " +
                    $"sender={RuleLog.Shown(sender)}, animal={RuleLog.Shown(animal)}");
            }

            return;
        }

        GameObject go = ZNetScene.instance.FindInstance(animal);
        AsksvinHarness h = go != null ? go.GetComponent<AsksvinHarness>() : null;
        if (h == null || !h.Harnessed || h.TowKey == 0L || (_vagon != null && _vagon.IsAttached()))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "MobileCannonTow.RPC_Hitch: returns because h == null || !h.Harnessed || h.TowKey == 0L || " +
                        "(_vagon != null && _vagon.IsAttached()) (line 136)");
            }

            return;
        }

        _nview.GetZDO().Set(KeyTow, h.TowKey);
        Animal = h;
        PlaceBehind(h);
        ModLog.Info("MobileCannonTow: " + name + " hitched to " + go.name + " " + animal + ", tow key " + h.TowKey);
    }

    private void RPC_Unhitch(long sender)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTow.RPC_Unhitch(sender={RuleLog.Shown(sender)})");
        }

        if (!_nview.IsOwner())
        {
            if (RuleLog.Due("MobileCannonTow.RPC_Unhitch:4", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.RPC_Unhitch:4", RuleLog.StatusSeconds,
                    $"MobileCannonTow.RPC_Unhitch: returns because !_nview.IsOwner() - sender={RuleLog.Shown(sender)}");
            }

            return;
        }

        Unhitch("E on the tow ring");
    }

    /// <summary>
    ///     The towing animal died or lost its harness (AsksvinHarness.Drop): every cannon towed by this key lets go
    ///     now. On death the animal's object is gone a frame later, and a cannon would otherwise wait the 10 s "not
    ///     loaded" grace with a joint to nothing (lab a9miss1). The owner unhitches; any other client drops its joint
    ///     and asks the owner.
    /// </summary>
    internal static void AnimalGone(long key, string why)
    {
        if (RuleLog.Due("MobileCannonTow.AnimalGone", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.AnimalGone", RuleLog.StatusSeconds,
                $"MobileCannonTow.AnimalGone(key={RuleLog.Shown(key)}, why={RuleLog.Shown(why)})");
        }

        if (key == 0L)
        {
            if (RuleLog.Due("MobileCannonTow.AnimalGone:5", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTow.AnimalGone:5", RuleLog.StatusSeconds,
                    $"MobileCannonTow.AnimalGone: returns because key == 0L - key={RuleLog.Shown(key)}, " +
                        $"why={RuleLog.Shown(why)}");
            }

            return;
        }

        foreach (MobileCannonTow t in FindObjectsByType<MobileCannonTow>(FindObjectsSortMode.None))
        {
            if (t == null || !t.IsValid || t._nview.GetZDO().GetLong(KeyTow) != key)
            {
                if (RuleLog.Due("MobileCannonTow.AnimalGone:161", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MobileCannonTow.AnimalGone:161", RuleLog.StatusSeconds,
                        $"MobileCannonTow.AnimalGone: skips to the next item (continue) because t == null || " +
                            $"!t.IsValid || t._nview.GetZDO().GetLong(KeyTow, 0L) != key (line 161) - " +
                            $"key={RuleLog.Shown(key)}, why={RuleLog.Shown(why)}");
                }

                continue;
            }

            if (t._nview.IsOwner())
            {
                t.Unhitch(why);
            }
            else
            {
                t.DropJoint();
                t._nview.InvokeRPC(RpcUnhitch);
            }
        }
    }

    private void Unhitch(string why)
    {
        DropJoint();
        if (IsValid && _nview.IsOwner())
        {
            _nview.GetZDO().Set(KeyTow, 0L);
        }

        Animal = null;
        ModLog.Info("MobileCannonTow: " + name + " unhitched (" + why + ")");
    }

    /// <summary>Snaps the cannon so its tow ring sits on the hook behind the tail, the trail towards the
    /// animal.</summary>
    private void PlaceBehind(AsksvinHarness h)
    {
        Transform a = h.transform;
        Vector3 forward = Vector3.ProjectOnPlane(a.forward, Vector3.up).normalized;
        var rot = Quaternion.LookRotation(forward, Vector3.up);
        Vector3 ringLocal = transform.InverseTransformPoint(Ring.position);
        Vector3 pos = a.TransformPoint(AsksvinHarness.HookLocal) - rot * ringLocal + Vector3.up * 0.15f;
        transform.SetPositionAndRotation(pos, rot);
        foreach (Rigidbody b in GetComponentsInChildren<Rigidbody>())
        {
            b.linearVelocity = Vector3.zero;
            b.angularVelocity = Vector3.zero;
        }

        Physics.SyncTransforms();
        ModLog.Info("MobileCannonTow: " + name + " snapped behind " + h.name + ", " + ClevisReport(h.transform));
    }

    /// <summary>Diagnostics for the clevis (T-009i): see MobileCannonTowSlope.ClevisReport.</summary>
    internal string ClevisReport(Transform animal)
    {
        string clevisReportResult = MobileCannonTowSlope.ClevisReport(transform, Ring, animal, HookNow);
        if (RuleLog.Due("MobileCannonTow.ClevisReport:6", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.ClevisReport:6", RuleLog.StatusSeconds,
                $"MobileCannonTow.ClevisReport: returns {RuleLog.Shown(clevisReportResult)}");
        }

        return clevisReportResult;
    }

    // ---- upright keeper (T-009: no flips at full speed or in 90 degree turns) ---- The hook sits 3.5 m behind the
    // Asksvin's root, 0.4 m up: when the animal turns, the hook swings sideways fast and yanks the trail end above the
    // wheels' contact, which rolls the cannon over. While towed, the owner holds roll (about the cannon's length)
    // towards the ground's sideways tilt and pitch inside a band: a spring and damper first, a hard limit (the excess
    // turned back, the rate taken out) when a yank still gets past it. Every hard hold is logged.
}

/// <summary>The cannon's tow ring at the end of the trail: E hitches the cannon to a harnessed Asksvin or unhitches
/// it.</summary>
internal sealed class MobileCannonTowRing : MonoBehaviour, Hoverable, Interactable
{
    internal MobileCannonTow Tow { get; set; }

    public string GetHoverName()
    {
        if (RuleLog.Due("MobileCannonTowRing.GetHoverName:8", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowRing.GetHoverName:8", RuleLog.StatusSeconds,
                $"MobileCannonTowRing.GetHoverName: returns 'Mobile Cannon tow ring' - tick " +
                    $"{System.Environment.TickCount}");
        }

        return "Mobile Cannon tow ring";
    }

    public string GetHoverText()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTowRing.GetHoverText - tick {System.Environment.TickCount}");
        }

        string what = Tow != null && Tow.Towed ? "Unhitch from the Asksvin" : "Hitch to a harnessed Asksvin";
        string getHoverText =
            Localization.instance.Localize(
                "Mobile Cannon tow ring\n[<color=yellow><b>$KEY_Use</b></color>] " + what);
        if (RuleLog.Due("MobileCannonTowRing.GetHoverText:420", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowRing.GetHoverText:420", RuleLog.StatusSeconds,
                $"MobileCannonTowRing.GetHoverText: returns {getHoverText} (line 420)");
        }

        return getHoverText;
    }

    public float GetHoverOffset()
    {
        if (RuleLog.Due("MobileCannonTowRing.GetHoverOffset:9", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowRing.GetHoverOffset:9", RuleLog.StatusSeconds,
                $"MobileCannonTowRing.GetHoverOffset: returns 0f - tick {System.Environment.TickCount}");
        }

        return 0f;
    }

    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        bool interactResult = !hold && Tow != null && Tow.Use(user as Player);
        if (RuleLog.Due("MobileCannonTowRing.Interact:10", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowRing.Interact:10", RuleLog.StatusSeconds,
                $"MobileCannonTowRing.Interact: returns {RuleLog.Shown(interactResult)}");
        }

        return interactResult;
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        if (RuleLog.Due("MobileCannonTowRing.UseItem:12", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowRing.UseItem:12", RuleLog.StatusSeconds,
                $"MobileCannonTowRing.UseItem: returns false - user={RuleLog.Shown(user)}, item={RuleLog.Shown(item)}");
        }

        return false;
    }
}
