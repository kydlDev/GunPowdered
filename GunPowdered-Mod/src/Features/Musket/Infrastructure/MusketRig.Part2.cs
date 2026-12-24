// MusketRig.Part2.cs - more members of MusketRig (class split: no class over 500 lines)

using System;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Integrations.HarmonyPatches;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Musket.Infrastructure;

internal sealed partial class MusketRig
{
    private const float SmallestFlatSquare = 1e-4f;

    // fast right now (one frame) - Running() adds the time it has lasted
    private bool FastNow()
    {
        Vector3 v = _character.GetVelocity();
        float speed = TestSpeed >= 0f && _character == Player.m_localPlayer
            ? TestSpeed
            : new Vector3(v.x, 0f, v.z).magnitude;
        bool fast = speed > MusketPoseRules.CarrySpeed &&
                    !_character.InDodge(); // a dodge roll is fast but is not running: an aimed musket stays aimed
        if (RuleLog.Take("MusketRig.FastNow", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketRig.FastNow", RuleLog.StatusSeconds, "MusketRig.FastNow: returns " + fast);
        }

        return fast;
    }

    // running = fast for at least MusketPoseRules.LowerAfterSeconds (lab a17full1: a speed spike at a test's start
    // lowered a fresh musket)
    private bool Running()
    {
        bool running = MusketPoseRules.RunsLongEnough(_runningFor);
        if (RuleLog.Take("MusketRig.Running", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketRig.Running", RuleLog.StatusSeconds,
                "MusketRig.Running: returns " + running + " (fast for " + _runningFor.ToString("0.00") + " s)");
        }

        return running;
    }

    // the owner lowers the musket while running; another player's rig reads the owner's choice from the ZDO
    private void UpdateRaised()
    {
        if (IsOwnRig)
        {
            _runningFor = FastNow() ? _runningFor + Time.deltaTime : 0f;
            bool next = MusketPoseRules.NextRaised(Raised, Running(), false);
            if (next != Raised)
            {
                Raised = next;
                ShareRaised();
            }

            if (RuleLog.Take("MusketRig.UpdateRaised:own", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.UpdateRaised:own", RuleLog.StatusSeconds,
                    "MusketRig.UpdateRaised: own rig, raised " + Raised);
            }

            return;
        }

        bool raised = !_nview.GetZDO().GetBool(LoweredKey);
        if (raised != Raised)
        {
            ModLog.Verbose(
                $"MusketRig: {_character?.name} {(raised ? "raises" : "lowers")} the musket (from its owner)");
        }

        Raised = raised;
    }

    private void ShareRaised()
    {
        ModLog.Verbose($"MusketRig: {_character?.name} musket {(Raised ? "raised" : "lowered")}");
        if (_nview == null || !_nview.IsValid() || !_nview.IsOwner())
        {
            if (RuleLog.Take("MusketRig.ShareRaised:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.ShareRaised:none", RuleLog.StatusSeconds,
                    $"MusketRig.ShareRaised: not the owner - nothing written - tick {Environment.TickCount}");
            }

            return;
        }

        _nview.GetZDO().Set(LoweredKey, !Raised);
        // the game's animation state follows: one-handed / left torch at the side (left arm free), the musket's own
        // state when raised (synced by the game)
        MusketAnimationStatePatch.Refresh(_character as Humanoid);
    }

    /// <summary>
    ///     D-155: the aim key. Raises the musket from the side with the raise animation (not while running) and takes
    ///     off whatever the left hand holds, so the musket is the only thing equipped. Expected outcome: "raising", or
    ///     why not ("running", "already aimed", "not the owner").
    /// </summary>
    internal string Aim()
    {
        if (!IsOwnRig)
        {
            ModLog.Verbose($"MusketRig.Aim: not the owner - returns why - tick {Environment.TickCount}");
            return "not the owner";
        }

        if (Raised)
        {
            ModLog.Verbose($"MusketRig.Aim: already aimed - returns why - tick {Environment.TickCount}");
            return "already aimed";
        }

        if (Running())
        {
            ModLog.Verbose($"MusketRig.Aim: running - returns why - tick {Environment.TickCount}");
            return "running";
        }

        Raised = MusketPoseRules.NextRaised(false, false, true);
        ShareRaised();
        string off = UnequipOffhand();
        ModLog.Info("MusketRig: " + _character.name + " raises the musket" + off);
        return "raising";
    }

    // whatever the player holds next to the musket (a torch, D-155) is taken off when the musket comes up
    private string UnequipOffhand()
    {
        var player = _character as Humanoid;
        ItemDrop.ItemData right = player != null ? RightItem(player) : null;
        if (right == null || right == MusketGun.Held(player as Player))
        {
            ModLog.Verbose($"MusketRig.UnequipOffhand: nothing in the other hand - tick {Environment.TickCount}");
            return "";
        }

        player.UnequipItem(right);
        ModLog.Verbose("MusketRig.UnequipOffhand: took off " + right.m_shared.m_name);
        return ", took off " + right.m_shared.m_name;
    }

    /// <summary>
    ///     D-155: the item next to the musket (a torch) goes into the LEFT hand, because the musket's model is in the
    ///     right hand.
    /// </summary>
    private void MoveOffhandItem()
    {
        GameObject other = _vis != null ? RightInstance(_vis) : null;
        bool isMusket = other != null && _model != null && _model.IsChildOf(other.transform);
        if (other == null || isMusket || _vis.m_leftHand == null || other.transform.parent == _vis.m_leftHand)
        {
            if (RuleLog.Take("MusketRig.MoveOffhandItem", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.MoveOffhandItem", RuleLog.StatusSeconds,
                    $"MusketRig.MoveOffhandItem: nothing to move - tick {Environment.TickCount}");
            }

            return;
        }

        Vector3 lp = other.transform.localPosition;
        Quaternion lr = other.transform.localRotation;
        other.transform.SetParent(_vis.m_leftHand, false);
        other.transform.localPosition = lp;
        other.transform.localRotation = lr;
        ModLog.Verbose(
            $"MusketRig: {_character?.name} - {other.name} moved to the left hand (the musket is in the right)");
    }

    /// <summary>
    ///     Turns the upper chest so the shouldered musket follows the look up or down (not while running or reloading).
    ///     Returns the pitch used.
    /// </summary>
    private float AimChest()
    {
        if (RuleLog.Take("MusketRig.AimChest", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketRig.AimChest", RuleLog.StatusSeconds,
                $"MusketRig.AimChest - tick {Environment.TickCount}");
        }

        if (CurrentAction == MusketAction.Reload || _carry > Half)
        {
            if (RuleLog.Take("MusketRig.AimChest:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.AimChest:1", RuleLog.StatusSeconds,
                    $"MusketRig.AimChest: returns 0f because CurrentAction == MusketAction.Reload || _carry > 0.5f - " +
                    $"_carry={RuleLog.Shown(_carry)}");
            }

            return 0f;
        }

        Transform chest = ChestBone();
        if (chest == null)
        {
            if (RuleLog.Take("MusketRig.AimChest:342", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.AimChest:342", RuleLog.StatusSeconds,
                    $"MusketRig.AimChest: returns 0f because chest == null (line 342) - chest={RuleLog.Shown(chest)}");
            }

            return 0f;
        }

        Transform body = _character.transform;
        Vector3 look = _character.GetLookDir();
        var flat = Vector3.ProjectOnPlane(look, body.up);
        if (flat.sqrMagnitude < SmallestFlatSquare)
        {
            if (RuleLog.Take("MusketRig.AimChest:346", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketRig.AimChest:346", RuleLog.StatusSeconds,
                    $"MusketRig.AimChest: returns 0f because flat.sqrMagnitude < 1e-4f (line 346) - tick " +
                    $"{Environment.TickCount}");
            }

            return 0f;
        }

        float pitch = Mathf.Clamp(Vector3.SignedAngle(flat.normalized, look, body.right), -MaxAimPitch, MaxAimPitch) *
                      (1f - _carry);
        chest.rotation = Quaternion.AngleAxis(pitch, body.right) * chest.rotation;
        float aimChest = pitch;
        if (RuleLog.Take("MusketRig.AimChest:349", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketRig.AimChest:349", RuleLog.StatusSeconds,
                $"MusketRig.AimChest: returns {aimChest} (line 349)");
        }

        return aimChest;
    }

    private Transform ChestBone()
    {
        Transform chest = _animator.GetBoneTransform(HumanBodyBones.UpperChest) ??
                          _animator.GetBoneTransform(HumanBodyBones.Chest);
        if (RuleLog.Take("MusketRig.ChestBone", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketRig.ChestBone", RuleLog.StatusSeconds,
                $"MusketRig.ChestBone: returns {RuleLog.Shown(chest)}");
        }

        return chest;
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
