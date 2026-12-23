// MobileCannonTow.cs - Towing one Mobile Cannon behind a harnessed Asksvin (D-063, D-116). The towing animal ...

using GunPowdered.Integrations.Valheim;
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
    private const float SearchPauseSeconds = 0.5f;
    private const double TowLogSeconds = 5d;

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
        Transform point = _vagon != null && _vagon.m_attachPoint != null
            ? MobileCannonTowSearch.FindPoint(this, _vagon.m_attachPoint) : null;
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
        long key = IsValid ? _nview.GetZDO().GetLong(KeyTow) : 0L;
        if (key != 0L)
        {
            Follow(key);
        }
        else if (IsValid)
        {
            LoseJoint();
            Animal = null;
        }
        else
        {
            // no network view: a preview of the piece, nothing is towed
        }

        if (RuleLog.Due("MobileCannonTow.Update", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.Update", RuleLog.StatusSeconds,
                $"MobileCannonTow.Update: valid {IsValid}, tow key {key}");
        }
    }

    private void Follow(long key)
    {
        FindAnimal(key);
        if (Animal != null)
        {
            Animal.ShowHitched(Ring);
        }

        LogOwners();
        TakeOver();
        if (_nview.IsOwner())
        {
            OwnerTick();
        }
        else
        {
            LoseJoint();
        }

        string logKey = "mc-tow-" + GetInstanceID();
        if (RuleLog.Due(logKey, TowLogSeconds))
        {
            ModLog.Every(logKey, TowLogSeconds,
                $"MobileCannonTow.Follow: {name} towed by key {key} " +
                $"({(Animal != null ? Animal.name : "not loaded")}), joint {_joint != null}, speed {Speed():0.0} m/s");
        }
    }

    private void FindAnimal(long key)
    {
        if ((Animal == null || Animal.TowKey != key) && Time.time >= _nextSearch)
        {
            _nextSearch = Time.time + SearchPauseSeconds; // searching all characters is cheap, but not every frame
            var found = AsksvinHarness.WithKey(key);
            if (found != Animal)
            {
                LoseJoint();
            }

            Animal = found;
        }

        if (Animal != null && Animal.TowKey != key)
        {
            Animal = null;
        }

        if (RuleLog.Due("MobileCannonTow.FindAnimal", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.FindAnimal", RuleLog.StatusSeconds,
                $"MobileCannonTow.FindAnimal: key {key}, found {Animal != null}");
        }
    }

    /// <summary>
    ///     This client moves the animal: it takes the cannon too, also when the client that had it never hands it back
    ///     (left, lagging, a lab puppet).
    /// </summary>
    private void TakeOver()
    {
        bool animalKnown = Animal != null && Animal.View != null && Animal.View.IsValid();
        bool take = animalKnown && !_nview.IsOwner() && AsksvinTowRules.OwnerMove(ZDOMan.GetSessionID(),
            _nview.GetZDO().GetOwner(), Animal.View.GetZDO().GetOwner()) == "pull";
        if (take)
        {
            _nview.ClaimOwnership();
            ModLog.Info("MobileCannonTow: " + name + " taken over from " + _lastCannonOwner +
                        " because this client owns the towing animal");
        }

        if (RuleLog.Due("MobileCannonTow.TakeOver", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.TakeOver", RuleLog.StatusSeconds,
                $"MobileCannonTow.TakeOver: animal known {animalKnown}, taken over {take}");
        }
    }

    private void LoseJoint()
    {
        bool had = _joint != null;
        if (had)
        {
            DropJoint();
        }

        if (RuleLog.Due("MobileCannonTow.LoseJoint", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTow.LoseJoint", RuleLog.StatusSeconds,
                $"MobileCannonTow.LoseJoint: there was a joint {had}");
        }
    }

    /// <summary>
    ///     E on the tow ring: unhitches a towed cannon, else hitches it to the nearest harnessed Asksvin. Expected
    ///     outcome: true when a request was sent.
    /// </summary>
    internal bool Use(Player p)
    {
        bool sent = false;
        if (p != null && IsValid)
        {
            sent = Towed ? AskUnhitch(p) : AskHitch(p);
        }

        ModLog.Verbose($"MobileCannonTow.Use: player there {p != null}, valid {IsValid}, returns {sent}");
        return sent;
    }

    private bool AskUnhitch(Player p)
    {
        _nview.InvokeRPC(RpcUnhitch);
        p.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_unhitched"));
        ModLog.Verbose($"MobileCannonTow.AskUnhitch: {name}, returns true");
        return true;
    }

    private bool AskHitch(Player p)
    {
        AsksvinHarness near = MobileCannonTowSearch.Nearest(Ring);
        string why = AsksvinTowRules.WhyNotHitch(false, HeldByHand(), near != null, MobileCannonTowSearch.Range());
        if (why == null)
        {
            _nview.InvokeRPC(RpcHitch, near.View.GetZDO().m_uid);
            p.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_hitched", near.Animal.GetHoverName()));
        }
        else
        {
            p.Message(MessageHud.MessageType.Center, PlayerText.Shown(why));
            ModLog.Decision("mobile cannon hitch", "refused", why + "; " + TowRing.Candidates(Ring, HeldByHand()));
        }

        ModLog.Verbose($"MobileCannonTow.AskHitch: {name}, returns {why == null}");
        return why == null;
    }

    private bool HeldByHand()
    {
        bool held = _vagon != null && _vagon.IsAttached();
        ModLog.Verbose($"MobileCannonTow.HeldByHand: {name}, returns {held}");
        return held;
    }

    private void RPC_Hitch(long sender, ZDOID animal)
    {
        bool free = _nview.IsOwner() && !Towed && !HeldByHand();
        GameObject go = free ? ZNetScene.instance.FindInstance(animal) : null;
        AsksvinHarness h = go != null ? go.GetComponent<AsksvinHarness>() : null;
        bool hitch = h != null && h.Harnessed && h.TowKey != 0L;
        if (hitch)
        {
            _nview.GetZDO().Set(KeyTow, h.TowKey);
            Animal = h;
            PlaceBehind(h);
            ModLog.Info("MobileCannonTow: " + name + " hitched to " + go.name + " " + animal + ", tow key " + h.TowKey);
        }

        ModLog.Verbose($"MobileCannonTow.RPC_Hitch: from {sender}, cannon free here {free}, animal loaded " +
                       $"{go != null}, hitched {hitch}");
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
        MobileCannonTow[] all = key != 0L
            ? FindObjectsByType<MobileCannonTow>(FindObjectsSortMode.None)
            : System.Array.Empty<MobileCannonTow>();
        foreach (MobileCannonTow t in all)
        {
            if (t != null && t.IsValid && t._nview.GetZDO().GetLong(KeyTow) == key)
            {
                t.LetGo(why);
            }
        }

        ModLog.Verbose($"MobileCannonTow.AnimalGone: key {key} ({why}), {all.Length} cannon(s) looked at");
    }

    private void LetGo(string why)
    {
        bool owner = _nview.IsOwner();
        if (owner)
        {
            Unhitch(why);
        }
        else
        {
            DropJoint();
            _nview.InvokeRPC(RpcUnhitch);
        }

        ModLog.Verbose($"MobileCannonTow.LetGo: {name}, {why}, owner {owner}");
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
}
