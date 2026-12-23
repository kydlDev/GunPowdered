// MusketRig.cs - The musket animations (D-092). Sits on every player; while that player holds the Iron ...

using GunPowdered.Core;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Integrations.HarmonyPatches;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Musket.Infrastructure;

/// <summary>
///     The musket animations (D-092). Sits on every player; while that player holds the Iron Musket it writes the arm
///     and finger muscles after the game's own animation each frame (<see cref="MusketPoseRules" />): the musket at the
///     right shoulder, the right hand on the trigger, the left hand under the fore-stock - or across the chest while
///     running, the recoil after a shot, the ramrod strokes of a reload. Legs, hips and spine keep the game's crossbow
///     animation, so walking, running and turning still work, and the chest follows where the player looks (up / down).
///     Runs on every client for every player, so all players with the mod see it.
/// </summary>
internal sealed partial class MusketRig : MonoBehaviour
{
    /// <summary>How far the chest turns the musket up or down with the look, at most (degrees).</summary>
    internal const float MaxAimPitch = 40f;

    private const string ModelName = "gp_model", BarrelName = "musket_barrel", RodName = "musket_ramrod";

    // D-098: the shooter's action (hold / fire / reload) reaches the other clients through the player's own ZDO: the
    // action and a counter that grows with every Play, so a second shot of the same kind still restarts the pose there
    internal const string ActionKey = "gp_musket_action",
        ActionSeqKey = "gp_musket_seq",
        StrokeKey = "gp_musket_stroke";

    // D-099: the idle animation bends the spine with every breath, which bobs a shouldered musket about 6 cm; while
    // aiming, the spine muscles (0..8: spine, chest, upper chest) follow the animation only slowly, so the posture
    // stays and the breathing tilt goes
    internal const int SpineMuscles = 9;
    internal const float SpineSeconds = 1.5f;

    // ---- D-155: raised (aimed at the shoulder) or lowered (at the right side). The owner decides; everyone else reads
    // it from the player's ZDO.

    /// <summary>D-155: true while the musket hangs at the side, in the player's ZDO (written by the player's own
    /// client).</summary>
    internal const string LoweredKey = "gp_musket_lowered";

    /// <summary>Test switch: true = the old behaviour (pose every frame) to compare (hook
    /// GunPowdered.musketSkipGuard).</summary>
    internal static bool NoSkipGuard { get; set; }

    // the left arm and left fingers in the pose arrays (MusketPoseRules.IsLeftArm), worked out once
    private static readonly bool[] LeftMask = BuildLeftMask();

    private static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> RightItem =
        AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_rightItem");

    /// <summary>
    ///     Test switch (hook GunPowdered.musketTestSpeed): a ground speed (m/s) used instead of the player's real one;
    ///     below 0 = off.
    /// </summary>
    internal static float TestSpeed = -1f;

    private static readonly AccessTools.FieldRef<VisEquipment, GameObject> RightInstance =
        AccessTools.FieldRefAccess<VisEquipment, GameObject>("m_rightItemInstance");

    private readonly float[] _muscles = new float[MusketPoses.Count];
    private readonly float[] _spine = new float[SpineMuscles];
    private Animator _animator;
    private float _carry, _actionStarted;
    private Character _character;
    private HumanPoseHandler _handler;

    private float _hipMin = float.MaxValue,
        _hipMax = float.MinValue,
        _chestMin = float.MaxValue,
        _chestMax = float.MinValue,
        _shoulderMin = float.MaxValue,
        _shoulderMax = float.MinValue;

    private bool _itemWasHeld;

    // the musket's height in the player's space, frame by frame (shake measurement)
    private float _lastHeight = float.NaN, _minHeight = float.MaxValue, _maxHeight = float.MinValue, _maxStep;
    private float _lastPosed;

    private int _measured;
    private Transform _model, _rod;
    private ZNetView _nview;
    private HumanPose _pose;

    // ---- D-155: the side carry placed in the body's space (the animation state - one-handed, left torch, crossbow,
    // running - bends the spine and shoulder differently, so the side pose's muscles alone pointed the musket a
    // different way in each): the right palm goes to a point beside the hip, palm up under the stock, fingers across
    // towards the body, the arm bent to it with a two-bone IK (the same as the authoring script, D-094).
    private Transform _rUpper, _rLower, _rHand, _rMid, _rThumb;
    private Vector3 _rodHome;

    private float _runningFor;

    private int _seq, _seenSeq = -1;
    private bool _spineSet;

    private float _stroke = MusketPoseRules.ReloadSecondsPerCartridge;

    // D-099: the arm bones as this rig left them; equal next frame = the animator did not run (game paused with ESC,
    // frozen frames), so the pose must NOT be read back and turned again (it wound the upper body down and back while
    // paused, user 2026-11-19 12:32)
    private Transform _upperL, _upperR;
    private VisEquipment _vis;
    private bool _wasHolding;
    private bool _wrote;
    private Quaternion _wroteL, _wroteR;

    /// <summary>Frames left alone because the animator did not run (for test hooks).</summary>
    internal int SkippedFrames { get; private set; }

    /// <summary>What the rig did in the last frame (for test hooks).</summary>
    internal string LastReport { get; private set; } = "not posed yet";

    /// <summary>The action the arms play now.</summary>
    internal MusketAction CurrentAction { get; private set; } = MusketAction.Hold;

    /// <summary>D-155: true while the musket is raised to the shoulder (it may be still coming up).</summary>
    internal bool Raised { get; private set; } = true;

    /// <summary>D-155: the musket is raised and the raise animation has finished, so it may fire.</summary>
    internal bool ReadyToFire => MusketPoseRules.ReadyToFire(Raised, _carry);

    private bool IsOwnRig => _nview == null || !_nview.IsValid() || _nview.IsOwner();

    private void LateUpdate()
    {
        if (_character != null && _character == Player.m_localPlayer)
        {
            MusketAmmoHud.Refresh(Player.m_localPlayer);
            MusketInput.Poll(Player.m_localPlayer);
        }

        bool holding = _character != null && _vis != null && _vis.m_rightHand != null && FindModel();
        if (holding != _wasHolding)
        {
            ModLog.Verbose($"MusketRig: {_character?.name} {(holding ? "holds" : "no longer holds")} the musket");
        }

        // the equipped musket ITEM (not its model: the game rebuilds the model when a torch or shield is equipped next
        // to it)
        bool itemHeld = IsOwnRig && _character is Player owner && MusketGun.Held(owner) != null;
        bool takenUp = itemHeld && !_itemWasHeld;
        _itemWasHeld = itemHeld;
        if (takenUp && !Raised)
        {
            // a musket taken in hand starts raised, also when it was put away while it hung at the side (lab a17full1:
            // the next test found it lowered)
            Raised = true;
            _carry = 0f;
            _runningFor = 0f;
            ShareRaised();
            ModLog.Info("MusketRig: " + _character.name + " took the musket in hand - raised");
        }

        _wasHolding = holding;
        if (!holding || !EnsureHandler())
        {
            Trace(holding ? "no pose handler" : "not holding");
            _wrote = false;
            _spineSet = false;
            if (RuleLog.Due("MusketRig.LateUpdate:271", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.LateUpdate:271", RuleLog.StatusSeconds,
                    $"MusketRig.LateUpdate: returns (line 271) - tick {System.Environment.TickCount}");
            }

            return;
        }

        // the action, the raised / lowered state and the carry follow the owner every frame, also in frames the pose
        // itself is skipped below
        FollowOwner();
        UpdateRaised();
        _carry = MusketPoseRules.NextCarry(_carry, Raised, Time.deltaTime);
        MoveOffhandItem();
        bool dodging = _character.InDodge();
        // getting up: the game's own 1 s wakeup timer (the animator bool "wakeup" stayed on after a kneel emote in lab
        // a17full2 and froze the pose)
        bool wakingUp = _character is Player sleeper && WakeupTimer(sleeper) >= 0f;
        if (MusketPoseRules.GameOwnsPose(wakingUp, _character.InCutscene(), dodging))
        {
            // getting up after joining / spawning (about 1 s), a cutscene or a dodge roll: the game's own animation
            // keeps the arms; the musket stays in the right hand where it was (its grip is under the hand), so it turns
            // with the hand through the roll
            if (dodging)
            {
                LastReport = "game pose (dodge), " + (Raised ? "raised" : "lowered") + ", carry " +
                             _carry.ToString("0.00");
            }

            _wrote = false;
            _spineSet = false;
            Trace("game pose (wakeup / cutscene)");
            if (RuleLog.Due("MusketRig.LateUpdate:wakeup", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.LateUpdate:wakeup", RuleLog.StatusSeconds,
                    $"MusketRig.LateUpdate: the game's own pose (getting up or cutscene) - returns - tick " +
                        $"{System.Environment.TickCount}");
            }

            return;
        }

        if (!NoSkipGuard && AnimatorDidNotRun())
        {
            SkippedFrames++;
            // the pose is skipped, but the model is placed again: something resets it on such frames (lab a17bjc2: 34.7
            // mm jump on every first skipped frame)
            float skipSeconds = Time.time - _actionStarted;
            PlaceModel(MusketPoseRules.ReloadWeight(CurrentAction, skipSeconds), skipSeconds);
            Trace("skip");
            if (RuleLog.Due("MusketRig.LateUpdate:298", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.LateUpdate:298", RuleLog.StatusSeconds,
                    $"MusketRig.LateUpdate: returns (line 298) - tick {System.Environment.TickCount}");
            }

            return;
        }

        float seconds = Time.time - _actionStarted;
        if (CurrentAction == MusketAction.Fire && seconds > MusketPoseRules.FireSeconds)
        {
            CurrentAction = MusketAction.Hold;
        }

        if (!MusketPoseRules.Evaluate(CurrentAction, seconds, _carry, _muscles, _stroke))
        {
            if (RuleLog.Due("MusketRig.LateUpdate:303", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.LateUpdate:303", RuleLog.StatusSeconds,
                    $"MusketRig.LateUpdate: returns because !MusketPoseRules.Evaluate(_action, seconds, _carry, " +
                        $"_muscles, _stroke) (line 303) - tick {System.Environment.TickCount}");
            }

            return;
        }

        float w = MusketPoseRules.ReloadWeight(CurrentAction, seconds);
        float leftWeight = MusketPoseRules.LeftArmWeight(_carry, w);
        _handler.GetHumanPose(ref _pose);
        for (int i = 0; i < MusketPoses.Count; i++)
        {
            int m = MusketPoses.First + i;
            // D-155: the left arm keeps the game's animation while the musket hangs at the side (the left hand is free)
            _pose.muscles[m] =
                LeftMask[i] ? _pose.muscles[m] + (_muscles[i] - _pose.muscles[m]) * leftWeight : _muscles[i];
        }

        SteadySpine(MusketPoseRules.SpineSteadiness(CurrentAction, _carry));
        // SetHumanPose also puts bone POSITIONS back to the avatar's: the hips (bodyPosition round-trip error that
        // piled up where the animator did not set them again, lab a17bjc2: 10-33 mm per write) and the shoulders - the
        // game moves both shoulders sideways every frame for a female character (CharacterAnimEvent.m_femaleHack);
        // undoing that moved her arms ~35 mm and, on frames her animator skipped, back again: the vibration the user
        // saw on Bjornita (user 2026-11-22). Those positions stay where the game put them.
        Transform hipsBone = _animator.GetBoneTransform(HumanBodyBones.Hips),
            lShoulder = _animator.GetBoneTransform(HumanBodyBones.LeftShoulder),
            rShoulder = _animator.GetBoneTransform(HumanBodyBones.RightShoulder);
        Vector3 hipsPos = hipsBone != null ? hipsBone.localPosition : Vector3.zero,
            lsPos = lShoulder != null ? lShoulder.localPosition : Vector3.zero,
            rsPos = rShoulder != null ? rShoulder.localPosition : Vector3.zero;
        Quaternion hipsRot = hipsBone != null ? hipsBone.localRotation : Quaternion.identity;
        _handler.SetHumanPose(ref _pose);
        if (hipsBone != null)
        {
            hipsBone.localPosition = hipsPos;
            hipsBone.localRotation = hipsRot;
        }

        if (lShoulder != null)
        {
            lShoulder.localPosition = lsPos;
        }

        if (rShoulder != null)
        {
            rShoulder.localPosition = rsPos;
        }

        float pitch = AimChest();
        SideArm(_carry * (1f - w));
        PlaceModel(w, seconds);
        RememberWrite();
        Measure();
        Trace("write");
        LastReport =
            $"{CurrentAction} {seconds:0.00} s, {(Raised ? "raised" : "lowered")}, carry {_carry:0.00}, chest pitch " +
                $"{pitch:0.0}, reload grip {w:0.00}, left arm {leftWeight:0.00}";

        if (RuleLog.IsOn())
        {
            ModLog.Every("musket-rig-" + _character.GetInstanceID(), 2f,
                "MusketRig: " + _character.name + " " + LastReport);
        }
    }

    private void OnDestroy()
    {
        if (RuleLog.Due("MusketRig.OnDestroy", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketRig.OnDestroy", RuleLog.StatusSeconds,
                $"MusketRig.OnDestroy: tick {System.Environment.TickCount}");
        }

        _handler?.Dispose();
    }

    /// <summary>Puts the rig on a player (once). Expected outcome: the player has exactly one rig.</summary>
    internal static MusketRig AttachTo(Character character)
    {
        if (character == null)
        {
            if (RuleLog.Due("MusketRig.AttachTo:68", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.AttachTo:68", RuleLog.StatusSeconds,
                    $"MusketRig.AttachTo: returns null because character == null (line 68) - " +
                        $"character={RuleLog.Shown(character)}");
            }

            return null;
        }

        MusketRig rig = character.GetComponent<MusketRig>() ?? character.gameObject.AddComponent<MusketRig>();
        rig._character = character;
        rig._vis = character.GetComponent<VisEquipment>();
        rig._nview = character.GetComponent<ZNetView>();
        ModLog.Verbose($"MusketRig: on {character.name}, visuals {rig._vis != null}");
        return rig;
    }

    /// <summary>
    ///     Where the muzzle of the musket in this player's hand is (world). Expected outcome: false while the player
    ///     holds no musket model.
    /// </summary>
    internal bool TryMuzzle(out Vector3 at)
    {
        if (RuleLog.Due("MusketRig.TryMuzzle", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketRig.TryMuzzle", RuleLog.StatusSeconds,
                $"MusketRig.TryMuzzle - tick {System.Environment.TickCount}");
        }

        at = Vector3.zero;
        if (_model == null || !_wasHolding)
        {
            if (RuleLog.Due("MusketRig.TryMuzzle:82", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.TryMuzzle:82", RuleLog.StatusSeconds,
                    $"MusketRig.TryMuzzle: returns false because _model == null || !_wasHolding (line 82) - " +
                        $"_model={RuleLog.Shown(_model)}, _wasHolding={RuleLog.Shown(_wasHolding)}");
            }

            return false;
        }

        at = _model.TransformPoint(new Vector3(0f, 0f, MusketPoses.MuzzleZ));
        if (RuleLog.Due("MusketRig.TryMuzzle:84", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketRig.TryMuzzle:84", RuleLog.StatusSeconds,
                $"MusketRig.TryMuzzle: returns true (line 84) - tick {System.Environment.TickCount}");
        }

        return true;
    }

    /// <summary>Starts an action (a shot's recoil, a reload) for this player; Hold ends it.</summary>
    internal void Play(MusketAction action, float strokeSeconds = MusketPoseRules.ReloadSecondsPerCartridge)
    {
        ModLog.Verbose($"MusketRig: {_character?.name} {CurrentAction} -> {action}" + (action == MusketAction.Reload
            ? " (" + strokeSeconds.ToString("0.00") + " s per cartridge)"
            : ""));
        CurrentAction = action;
        _stroke = strokeSeconds;
        _actionStarted = Time.time;
        Share(action);
    }

    // the owner (the player's own client) writes the action for everyone else
    private void Share(MusketAction action)
    {
        if (RuleLog.Due("MusketRig.Share", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketRig.Share", RuleLog.StatusSeconds, $"MusketRig.Share(action={RuleLog.Shown(action)})");
        }

        if (_nview == null || !_nview.IsValid() || !_nview.IsOwner())
        {
            if (RuleLog.Due("MusketRig.Share:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.Share:1", RuleLog.StatusSeconds,
                    $"MusketRig.Share: returns because _nview == null || !_nview.IsValid() || !_nview.IsOwner() - " +
                        $"action={RuleLog.Shown(action)}, _nview={RuleLog.Shown(_nview)}");
            }

            return;
        }

        ZDO zdo = _nview.GetZDO();
        _seq = zdo.GetInt(ActionSeqKey) + 1;
        zdo.Set(ActionKey, (int)action);
        zdo.Set(StrokeKey,
            _stroke); // D-157: the reload stroke the Muskets skill gave (other clients play the same length)
        zdo.Set(ActionSeqKey, _seq);
        _seenSeq = _seq;
    }

    // another player's rig: start the action that player's client wrote (once per counter step). Expected outcome: true
    // when a new action began.
    private bool FollowOwner()
    {
        if (_nview == null || !_nview.IsValid() || _nview.IsOwner())
        {
            if (RuleLog.Due("MusketRig.FollowOwner:113", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.FollowOwner:113", RuleLog.StatusSeconds,
                    "MusketRig.FollowOwner: returns false because _nview == null || !_nview.IsValid() || " +
                        "_nview.IsOwner() (line 113)");
            }

            return false;
        }

        ZDO zdo = _nview.GetZDO();
        int seq = zdo.GetInt(ActionSeqKey, MusketPoseRules.NoActionYet);
        // joining late: a past action is not replayed; but the shooter's very first action is (it was swallowed before,
        // lab a17bjornita3)
        if (!MusketPoseRules.IsNewAction(seq, _seenSeq, out _seenSeq))
        {
            if (RuleLog.Due("MusketRig.FollowOwner:117", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.FollowOwner:117", RuleLog.StatusSeconds,
                    $"MusketRig.FollowOwner: returns false because !MusketPoseRules.IsNewAction(seq, _seenSeq, out " +
                        $"_seenSeq) (line 117) - tick {System.Environment.TickCount}");
            }

            return false;
        }

        CurrentAction = (MusketAction)zdo.GetInt(ActionKey);
        _stroke = zdo.GetFloat(StrokeKey, MusketPoseRules.ReloadSecondsPerCartridge);
        _actionStarted = Time.time;
        ModLog.Verbose($"MusketRig: {_character?.name} plays {CurrentAction} from its owner (step {seq})");
        return true;
    }

    private static bool[] BuildLeftMask()
    {
        bool[] mask = new bool[MusketPoses.Count];
        for (int i = 0; i < mask.Length; i++)
        {
            mask[i] = MusketPoseRules.IsLeftArm(i);
        }

        ModLog.Verbose("MusketRig.BuildLeftMask: " + MusketPoses.Count + " pose muscles mapped");
        return mask;
    }
}
