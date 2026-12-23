// AsksvinReverse.cs - D-144 (T-014): backing an Asksvin up, so it can be put in front of the Mobile Cannon ...

using System.Collections.Generic;
using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Domain;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     D-144 (T-014): backing an Asksvin up, so it can be put in front of the Mobile Cannon to hitch it. Ridden: S
///     walks it backwards at half its walk speed, A / D turn it slowly (the rider's input reaches the animal's owner by
///     RPC, like the game's own saddle controls). On foot: E on the saddle's chest rope
///     (<see cref="AsksvinLeadRope" />) takes it by the rope (toggle); walking into it backs it up, walking off leads
///     it forward, it turns to face the player. The animal's owner drives it from <c>MonsterAI.UpdateAI</c>
///     (AsksvinReversePatch) while either is on. Added to every Asksvin with the harness state.
/// </summary>
internal sealed class AsksvinReverse : MonoBehaviour
{
    private const string RpcRide = "gp_rev_ride", RpcLead = "gp_rev_lead", KeyLeader = "gp_rev_leader";

    /// <summary>
    ///     The Asksvins that walk backwards this frame: their turn ignores the move direction (Character.UpdateRotation
    ///     would turn them round).
    /// </summary>
    internal static readonly HashSet<Character> Backing = new();

    private static readonly Dictionary<MonsterAI, AsksvinReverse> ByAi = new();

    /// <summary>The move direction a backing Asksvin's turn must ignore (Character.m_moveDir).</summary>
    internal static readonly AccessTools.FieldRef<Character, Vector3> MoveDir =
        AccessTools.FieldRefAccess<Character, Vector3>("m_moveDir");

    private MonsterAI _ai;
    private Character _character;
    private float _grabAhead;

    private bool _leadWalk;

    // user 21:46: holding the rope, the Asksvin moves WITH the player along its own axis (towards its back -> it walks
    // backwards, forward -> forward), measured from where the player stood when taking the rope; it keeps its heading
    // (no turning towards the player: leading, not following)
    private ZDOID _ledBy = ZDOID.None;

    private ZNetView _nview;
    private bool _rideBack, _sentBack;
    private int _rideTurn, _sentTurn;
    private Tameable _tame;

    /// <summary>Whether this Asksvin walks backwards now (owner side): a hitched cannon is kept straight behind
    /// it.</summary>
    internal bool IsBacking => _character != null && Backing.Contains(_character);

    /// <summary>
    ///     The player leading it by the chest rope (ZDO, so every client's hover text agrees). Expected outcome:
    ///     ZDOID.None when nobody leads it.
    /// </summary>
    internal ZDOID Leader => _nview != null && _nview.IsValid() ? _nview.GetZDO().GetZDOID(KeyLeader) : ZDOID.None;

    /// <summary>Whether it wears a saddle (only then has it the chest rope).</summary>
    internal bool Saddled => _nview != null && _nview.IsValid() && _nview.GetZDO().GetBool(ZDOVars.s_haveSaddleHash);

    private void Awake()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinReverse.Awake - tick {System.Environment.TickCount}");
        }

        _nview = GetComponent<ZNetView>();
        _character = GetComponent<Character>();
        _ai = GetComponent<MonsterAI>();
        _tame = GetComponent<Tameable>();
        if (_nview != null && _nview.IsValid())
        {
            _nview.Register<bool, int>(RpcRide, RPC_Ride);
            _nview.Register<ZDOID>(RpcLead, RPC_Lead);
        }

        if (_ai != null)
        {
            ByAi[_ai] = this;
        }

        AsksvinLeadRope.AddTo(this);
    }

    private void OnDestroy()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinReverse.OnDestroy - tick {System.Environment.TickCount}");
        }

        if (_ai != null)
        {
            ByAi.Remove(_ai);
        }

        if (_character != null)
        {
            Backing.Remove(_character);
        }
    }

    /// <summary>The Asksvin a MonsterAI belongs to, if it has backing. Expected outcome: null for every other
    /// creature.</summary>
    internal static AsksvinReverse Of(MonsterAI ai)
    {
        if (RuleLog.Due("AsksvinReverse.Of", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.Of", RuleLog.StatusSeconds, "AsksvinReverse.Of(ai=" + RuleLog.Shown(ai) + ")");
        }

        AsksvinReverse r;
        AsksvinReverse ofResult = ai != null && ByAi.Count > 0 && ByAi.TryGetValue(ai, out r) ? r : null;
        if (RuleLog.Due("AsksvinReverse.Of:70", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.Of:70", RuleLog.StatusSeconds,
                $"AsksvinReverse.Of: returns {ofResult} (line 70)");
        }

        return ofResult;
    }

    /// <summary>
    ///     The rider's controls (local player, every frame from Sadle.ApplyControlls): sends back / turn to the owner
    ///     when they change.
    /// </summary>
    internal void RiderInput(Vector3 moveDir, bool run)
    {
        bool back = AsksvinReverseRules.WantsBack(moveDir.z, run);
        int turn = back ? AsksvinReverseRules.TurnInput(moveDir.x) : 0;
        if (back == _sentBack && turn == _sentTurn)
        {
            if (RuleLog.Due("AsksvinReverse.RiderInput:same", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinReverse.RiderInput:same", RuleLog.StatusSeconds,
                    $"AsksvinReverse.RiderInput: unchanged - returns - moveDir={RuleLog.Shown(moveDir)}, " +
                        $"run={RuleLog.Shown(run)}");
            }

            return;
        }

        _sentBack = back;
        _sentTurn = turn;
        _nview.InvokeRPC(RpcRide, back, turn);
        ModLog.Info($"AsksvinReverse: {name} rider back {back}, turn {turn}");
    }

    private void RPC_Ride(long sender, bool back, int turn)
    {
        if (!_nview.IsOwner())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"AsksvinReverse.RPC_Ride: not the owner - returns - sender={RuleLog.Shown(sender)}, " +
                    $"back={RuleLog.Shown(back)}, turn={RuleLog.Shown(turn)}");
            }

            return;
        }

        _rideBack = back;
        _rideTurn = turn;
        ModLog.Verbose($"AsksvinReverse.RPC_Ride: back {back}, turn {turn} - returns");
    }

    /// <summary>
    ///     E on the chest rope: takes it by the rope, or lets go when this player already leads it. Expected outcome:
    ///     true when the request was sent.
    /// </summary>
    internal bool ToggleLead(Player player)
    {
        if (player == null || !Saddled)
        {
            ModLog.Verbose($"AsksvinReverse.ToggleLead: no player or no saddle - returns false - " +
                $"player={RuleLog.Shown(player)}");
            return false;
        }

        ZDOID me = player.GetZDOID();
        ZDOID next = Leader == me ? ZDOID.None : me;
        _nview.InvokeRPC(RpcLead, next);
        ModLog.Info(
            $"AsksvinReverse: {name} {(next == ZDOID.None ? "let go of" : "led by the chest rope by")} " +
                $"{player.GetPlayerName()}");
        return true;
    }

    private void RPC_Lead(long sender, ZDOID leader)
    {
        if (!_nview.IsOwner())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"AsksvinReverse.RPC_Lead: not the owner - returns - sender={RuleLog.Shown(sender)}, " +
                    $"leader={RuleLog.Shown(leader)}");
            }

            return;
        }

        _nview.GetZDO().Set(KeyLeader, leader);
        ModLog.Verbose("AsksvinReverse.RPC_Lead: leader " + leader + " - returns");
    }

    /// <summary>
    ///     Owner side, every AI step: drives the animal while it is backed by its rider or led by the rope. Expected
    ///     outcome: true when this took over the step (the game's AI is skipped), false when the game's AI runs as
    ///     usual.
    /// </summary>
    internal bool Drive(float dt)
    {
        bool ours = IsMoved();
        bool ridden = ours && Ridden();
        bool driven;
        _rideBack = _rideBack && (ridden || !ours);
        if (ours && _rideBack)
        {
            Back(dt, _rideTurn);
            driven = true;
        }
        else if (ours && !ridden && HasLeader)
        {
            driven = FollowLeader(Leader, dt);
        }
        else
        {
            StandDown(ours);
            driven = false;
        }

        if (RuleLog.Due("AsksvinReverse.Drive", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.Drive", RuleLog.StatusSeconds,
                $"AsksvinReverse.Drive: moved here {ours}, ridden {ridden}, returns {driven}");
        }

        return driven;
    }

    private bool HasLeader => Saddled && Leader != ZDOID.None;

    /// <summary>True for a living animal that this client moves.</summary>
    private bool IsMoved()
    {
        bool alive = _character != null && _ai != null && !_character.IsDead();
        bool moved = alive && _nview.IsValid() && _nview.IsOwner();
        if (RuleLog.Due("AsksvinReverse.IsMoved", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.IsMoved", RuleLog.StatusSeconds, $"AsksvinReverse.IsMoved: returns {moved}");
        }

        return moved;
    }

    private void StandDown(bool ours)
    {
        if (ours)
        {
            _ledBy = ZDOID.None;
            EndLeadWalk();
        }

        StopBacking();
        if (RuleLog.Due("AsksvinReverse.StandDown", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.StandDown", RuleLog.StatusSeconds, $"AsksvinReverse.StandDown: ours {ours}");
        }
    }

    private bool FollowLeader(ZDOID leader, float dt)
    {
        GameObject go = ZNetScene.instance != null ? ZNetScene.instance.FindInstance(leader) : null;
        bool led = go != null && Lead(leader, go.transform.position, dt);
        if (go == null)
        {
            LetGo("the leader is not loaded");
        }

        if (RuleLog.Due("AsksvinReverse.FollowLeader", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.FollowLeader", RuleLog.StatusSeconds,
                $"AsksvinReverse.FollowLeader: leader loaded {go != null}, returns {led}");
        }

        return led;
    }

    private bool Lead(ZDOID leader, Vector3 player, float dt)
    {
        Vector3 rope = AsksvinLeadRope.WorldPoint(this);
        Vector3 fwd = Flat(transform.forward);
        Vector3 toPlayer = player - rope;
        toPlayer.y = 0f;
        float ahead = Vector3.Dot(toPlayer, fwd);
        TakeRope(leader, ahead);

        string what = AsksvinReverseRules.Lead(ahead, _grabAhead, toPlayer.magnitude);
        if (RuleLog.IsOn() && ModLog.IsDue("asksvin-lead-" + GetInstanceID(), RuleLog.StatusSeconds))
        {
            ModLog.Every("asksvin-lead-" + GetInstanceID(), RuleLog.StatusSeconds,
                $"AsksvinReverse: {name} led, player moved {ahead - _grabAhead:0.00} m along it since taking the " +
                    $"rope - {what}");
        }

        if (what == "let go")
        {
            LetGo("the player walked off");
            if (RuleLog.Due("AsksvinReverse.Lead:letgo", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinReverse.Lead:letgo", RuleLog.StatusSeconds,
                    $"AsksvinReverse.Lead: returns false (let go) - leader={RuleLog.Shown(leader)}, " +
                        $"player={RuleLog.Shown(player)}, dt={RuleLog.Shown(dt)}");
            }

            return false;
        }

        if (what == "back")
        {
            EndLeadWalk();
            Back(dt, 0f);
            if (RuleLog.Due("AsksvinReverse.Lead:back", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinReverse.Lead:back", RuleLog.StatusSeconds,
                    $"AsksvinReverse.Lead: returns true (back) - leader={RuleLog.Shown(leader)}, " +
                        $"player={RuleLog.Shown(player)}, dt={RuleLog.Shown(dt)}");
            }

            return true;
        }

        StopBacking();
        if (what == "forward")
        {
            _character.SetWalk(true);
            _leadWalk = true;
            _ai.MoveTowards(fwd, false);
            if (RuleLog.Due("AsksvinReverse.Lead:forward", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinReverse.Lead:forward", RuleLog.StatusSeconds,
                    $"AsksvinReverse.Lead: returns true (forward) - leader={RuleLog.Shown(leader)}, " +
                        $"player={RuleLog.Shown(player)}, dt={RuleLog.Shown(dt)}");
            }

            return true;
        }

        EndLeadWalk();
        _ai.StopMoving();
        if (RuleLog.Due("AsksvinReverse.Lead:stay", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.Lead:stay", RuleLog.StatusSeconds,
                $"AsksvinReverse.Lead: returns true (stay) - leader={RuleLog.Shown(leader)}, " +
                    $"player={RuleLog.Shown(player)}, dt={RuleLog.Shown(dt)}");
        }

        return true;
    }

    private void TakeRope(ZDOID leader, float ahead)
    {
        if (leader != _ledBy)
        {
            _ledBy = leader;
            _grabAhead = ahead;
            ModLog.Info($"AsksvinReverse: {name} rope taken, player {ahead:0.00} m ahead of the rope");
        }
        if (RuleLog.Due("AsksvinReverse.TakeRope", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.TakeRope", RuleLog.StatusSeconds,
                $"AsksvinReverse.TakeRope: led by {_ledBy}, first {_grabAhead:0.00} m ahead");
        }
    }

    // a led Asksvin walks (not jogs) after the player; the game's AI gets its own pace back afterwards
    private void EndLeadWalk()
    {
        if (!_leadWalk)
        {
            if (RuleLog.Due("AsksvinReverse.EndLeadWalk:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinReverse.EndLeadWalk:none", RuleLog.StatusSeconds,
                    $"AsksvinReverse.EndLeadWalk: not walking - returns - tick {System.Environment.TickCount}");
            }

            return;
        }

        _leadWalk = false;
        _character.SetWalk(false);
        ModLog.Verbose($"AsksvinReverse.EndLeadWalk: walk off - returns - tick {System.Environment.TickCount}");
    }

    private void LetGo(string why)
    {
        EndLeadWalk();
        StopBacking();
        if (_nview.IsOwner())
        {
            _nview.GetZDO().Set(KeyLeader, ZDOID.None);
        }

        ModLog.Info("AsksvinReverse: " + name + " let go of the chest rope - " + why);
    }

    // walks backwards at half the walk speed, facing ahead (turned by turn x the backing turn rate)
    private void Back(float dt, float turn)
    {
        Vector3 f = Quaternion.Euler(0f, AsksvinReverseRules.TurnStep(turn, dt), 0f) * Flat(transform.forward);
        _character.SetLookDir(f);
        _character.SetRun(false);
        _character.SetWalk(true);
        _character.SetMoveDir(-f * AsksvinReverseRules.BackSpeedFactor);
        if (!Backing.Add(_character))
        {
            if (RuleLog.Due("AsksvinReverse.Back:180", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinReverse.Back:180", RuleLog.StatusSeconds,
                    $"AsksvinReverse.Back: returns because !Backing.Add(_character) (line 180) - " +
                        $"dt={RuleLog.Shown(dt)}, turn={RuleLog.Shown(turn)}, _character={RuleLog.Shown(_character)}");
            }

            return;
        }

        string by = Ridden() ? "rider" : "chest rope";
        FlightRecorder.Track(_character, "Asksvin backing up (" + by + ")",
            () => "walks backwards at half its walk speed, backing " + IsBacking + ", leader " + Leader);
        ModLog.Info($"AsksvinReverse: {name} walks backwards ({by})");
    }

    private void StopBacking()
    {
        if (_character == null || !Backing.Remove(_character))
        {
            if (RuleLog.Due("AsksvinReverse.StopBacking:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinReverse.StopBacking:none", RuleLog.StatusSeconds,
                    $"AsksvinReverse.StopBacking: was not backing - returns - tick {System.Environment.TickCount}");
            }

            return;
        }

        _character.SetWalk(false);
        _character.SetMoveDir(Vector3.zero);
        ModLog.Info("AsksvinReverse: " + name + " stops walking backwards");
    }

    private bool Ridden()
    {
        if (RuleLog.Due("AsksvinReverse.Ridden", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.Ridden", RuleLog.StatusSeconds,
                $"AsksvinReverse.Ridden - tick {System.Environment.TickCount}");
        }

        Sadle s = _tame != null ? _tame.m_saddle : null;
        bool ridden = s != null && s.HaveValidUser();
        if (RuleLog.Due("AsksvinReverse.Ridden:198", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.Ridden:198", RuleLog.StatusSeconds,
                $"AsksvinReverse.Ridden: returns {ridden} (line 198)");
        }

        return ridden;
    }

    private static Vector3 Flat(Vector3 v)
    {
        if (RuleLog.Due("AsksvinReverse.Flat", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.Flat", RuleLog.StatusSeconds, "AsksvinReverse.Flat(v=" + RuleLog.Shown(v)
                + ")");
        }

        v.y = 0f;
        Vector3 flat = v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        if (RuleLog.Due("AsksvinReverse.Flat:205", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinReverse.Flat:205", RuleLog.StatusSeconds,
                $"AsksvinReverse.Flat: returns {flat} (line 205)");
        }

        return flat;
    }
}
