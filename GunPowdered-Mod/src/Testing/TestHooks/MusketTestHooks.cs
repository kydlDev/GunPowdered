// MusketTestHooks.cs - TestLab hooks for the Iron Musket's hand look (D-088 step 0): set the hand pose and ...

using System.Collections.Generic;
using System.Linq;
using System;
using System.IO;
using System.Text;
using BepInEx;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Features.Musket.Infrastructure;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

/// <summary>TestLab hooks for the Iron Musket's hand look (D-088 step 0): set the hand pose and say what the player
/// holds.</summary>
internal static partial class MusketTestHooks
{
    private const string FreeCamName = "gp_freecam";

    /// <summary>
    ///     Puts the musket's hand model at a position (metres) and rotation (degrees) in the item's attach space; the
    ///     next equip shows it. Returns the pose set.
    /// </summary>
    [TestHook("GunPowdered.musketHandPose")]
    private static string HandPose(double x, double y, double z, double rx, double ry, double rz)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.HandPose(x={x}, y={y}, z={z}, rx={rx}, ry={ry}, rz={rz})");
        }

        var pos = new Vector3((float)x, (float)y, (float)z);
        var rot = new Vector3((float)rx, (float)ry, (float)rz);
        bool ok = MusketSetup.SetHandPose(pos, rot);
        string handPose = (ok ? "pose " : "no model ") + pos.ToString("0.00") + " " + rot.ToString("0");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.HandPose: returns {handPose} (line 19)");
        }

        return handPose;
    }

    /// <summary>
    ///     What the local player holds right now: the item name, its animation state, whether the weapon counts as
    ///     loaded, and the hand model's renderers.
    /// </summary>
    [TestHook("GunPowdered.musketHeld")]
    private static string Held()
    {
        if (RuleLog.Due("MusketTestHooks.Held", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketTestHooks.Held", RuleLog.StatusSeconds, "MusketTestHooks.Held()");
        }

        Player p = Player.m_localPlayer;
        ItemDrop.ItemData w = p != null ? p.GetCurrentWeapon() : null;
        if (w == null)
        {
            if (RuleLog.Due("MusketTestHooks.Held:29", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketTestHooks.Held:29", RuleLog.StatusSeconds,
                    "MusketTestHooks.Held: returns \"nothing in hand\" because w == null (line 29)");
            }

            return "nothing in hand";
        }

        int renderers = 0;
        foreach (Renderer r in p.GetComponentsInChildren<Renderer>(false))
        {
            if (r.enabled && r.transform.name.StartsWith("musket_"))
            {
                renderers++;
            }
        }

        string held = w.m_shared.m_name + ", animation " + w.m_shared.m_animationState + ", type " +
                      w.m_shared.m_itemType + ", loaded " + p.IsWeaponLoaded() + ", musket renderers " + renderers;
        if (RuleLog.Due("MusketTestHooks.Held:32", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketTestHooks.Held:32", RuleLog.StatusSeconds,
                $"MusketTestHooks.Held: returns {held} (line 32)");
        }

        return held;
    }

    /// <summary>
    ///     Where the right hand joint points while the player holds the musket: the hand's local X, Y and Z axes and
    ///     the hand position, all in the player's local space (forward = +Z, up = +Y, right = +X), plus the shoulder
    ///     height, so the musket can be turned to point forward and put at the shoulder (D-088).
    /// </summary>
    [TestHook("GunPowdered.musketHandAxes")]
    private static string HandAxes()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MusketTestHooks.HandAxes()");
        }

        Player p = Player.m_localPlayer;
        VisEquipment vis = p != null ? p.GetComponent<VisEquipment>() : null;
        if (vis == null || vis.m_rightHand == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "MusketTestHooks.HandAxes: returns \"no hand\" because vis == null || vis.m_rightHand == null " +
                        "(line 45)");
            }

            return "no hand";
        }

        Transform hand = vis.m_rightHand, body = p.transform;
        Vector3 x = body.InverseTransformDirection(hand.right),
            y = body.InverseTransformDirection(hand.up),
            z = body.InverseTransformDirection(hand.forward);
        Vector3 pos = body.InverseTransformPoint(hand.position);
        Transform head = vis.m_helmet != null ? vis.m_helmet : null;
        string handAxes = "hand X " + x.ToString("0.00") + " Y " + y.ToString("0.00") + " Z " + z.ToString("0.00") +
                          " at " + pos.ToString("0.00") + " head " + (head != null
                              ? body.InverseTransformPoint(head.position).ToString("0.00")
                              : "n/a");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.HandAxes: returns {handAxes} (line 50)");
        }

        return handAxes;
    }

    /// <summary>
    ///     Poses the musket model that is in the player's hand RIGHT NOW (position in metres, rotation in degrees, in
    ///     the item's attach space), so poses can be tried one after the other without re-equipping.
    /// </summary>
    [TestHook("GunPowdered.musketLivePose")]
    private static string LivePose(double x, double y, double z, double rx, double ry, double rz)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.LivePose(x={x}, y={y}, z={z}, rx={rx}, ry={ry}, rz={rz})");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("MusketTestHooks.LivePose: returns \"no player\" because p == null (line 59)");
            }

            return "no player";
        }

        int n = 0;
        foreach (Transform t in p.GetComponentsInChildren<Transform>(false))
        {
            if (t.name != "gp_model" || t.parent == null || !t.parent.name.StartsWith("attach"))
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "MusketTestHooks.LivePose: skips to the next item (continue) because t.name != \"gp_model\" " +
                            "|| t.parent == null || !t.parent.name.StartsWith(\"attach\") (line 63)");
                }

                continue;
            }

            t.localPosition = new Vector3((float)x, (float)y, (float)z);
            t.localEulerAngles = new Vector3((float)rx, (float)ry, (float)rz);
            n++;
        }

        string livePose = "live pose on " + n + " model(s) " + x.ToString("0.00") + "," + y.ToString("0.00") + "," +
                          z.ToString("0.00") + " rot " + rx.ToString("0") + "," + ry.ToString("0") + "," +
                          rz.ToString("0");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.LivePose: returns {livePose} (line 68)");
        }

        return livePose;
    }

    /// <summary>
    ///     A free camera that orbits the local player: azimuth 0 = behind, 90 = right side, 180 = front (degrees),
    ///     elevation above the chest height (degrees), distance in metres. It is a second camera drawn over the game
    ///     camera, so screenshots show it; freeCamOff removes it. Returns the camera position.
    /// </summary>
    [TestHook("GunPowdered.freeCam")]
    private static string FreeCam(double azimuth, double elevation, double metres)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.FreeCam(azimuth={azimuth}, elevation={elevation}, metres={metres})");
        }

        Player p = Player.m_localPlayer;
        Camera main = Camera.main;
        if (p == null || main == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "MusketTestHooks.FreeCam: returns \"no player or main camera\" because p == null || main == null " +
                        "(line 83)");
            }

            return "no player or main camera";
        }

        var go = GameObject.Find(FreeCamName);
        if (go == null)
        {
            go = new GameObject(FreeCamName);
            go.AddComponent<Camera>();
        }

        Camera cam = go.GetComponent<Camera>();
        cam.CopyFrom(main);
        cam.depth = main.depth + 1f;
        Vector3 centre = p.transform.position + Vector3.up * 1.3f;
        Vector3 behind = -p.transform.forward;
        Vector3 pos = centre + Quaternion.AngleAxis(-(float)azimuth, Vector3.up) *
            (Quaternion.AngleAxis((float)elevation, p.transform.right) * behind) * (float)metres;
        go.transform.position = pos;
        go.transform.LookAt(centre);
        string freeCamResult = "free camera at " + pos.ToString("0.0");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.FreeCam: returns {freeCamResult} (line 98)");
        }

        return freeCamResult;
    }

    /// <summary>Removes the free camera again.</summary>
    [TestHook("GunPowdered.freeCamOff")]
    private static string FreeCamOff()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MusketTestHooks.FreeCamOff()");
        }

        var go = GameObject.Find(FreeCamName);
        if (go == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("MusketTestHooks.FreeCamOff: returns \"no free camera\" because go == null (line 107)");
            }

            return "no free camera";
        }

        Object.Destroy(go);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MusketTestHooks.FreeCamOff: returns \"free camera removed\" (line 109)");
        }

        return "free camera removed";
    }

    /// <summary>
    ///     Writes what the custom musket clips need to know about the player rig to the file (a lab output): the
    ///     Animator's controller, avatar, parameters, the clip names of its controller, the current state hash of every
    ///     layer, and the transform path of every humanoid bone. Returns a one-line count.
    /// </summary>
    [TestHook("GunPowdered.musketAnimatorDump")]
    private static string AnimatorDump(string file)
    {
        Player p = Player.m_localPlayer;
        Animator anim = p != null ? p.GetComponentInChildren<Animator>() : null;
        string answer = "no animator";
        if (anim != null)
        {
            RuntimeAnimatorController controller = anim.runtimeAnimatorController;
            List<string> bones = BoneLines(anim);
            var lines = new List<string>
            {
                $"controller {(controller != null ? controller.name : "none")}, avatar " +
                $"{(anim.avatar != null ? anim.avatar.name : "none")}, humanoid {anim.isHuman}, root " +
                $"{anim.transform.name}",
                "layers " + anim.layerCount
            };
            lines.AddRange(Enumerable.Range(0, anim.layerCount).Select(i =>
                $"  layer {i} {anim.GetLayerName(i)} weight {anim.GetLayerWeight(i)} state " +
                $"{anim.GetCurrentAnimatorStateInfo(i).shortNameHash} length " +
                $"{anim.GetCurrentAnimatorStateInfo(i).length:0.00}"));
            lines.Add("parameters");
            lines.AddRange(anim.parameters.Select(prm => "  " + prm.type + " " + prm.name));
            lines.Add("clips");
            AnimationClip[] clips = controller != null ? controller.animationClips : Array.Empty<AnimationClip>();
            lines.AddRange(clips.Select(c =>
                $"  {c.name} {c.length:0.00} s, loop {c.isLooping}, humanMotion {c.humanMotion}"));
            lines.Add("bones (HumanBodyBones -> path from the animator root)");
            lines.AddRange(bones);
            File.WriteAllLines(CacheFile(file), lines);
            answer = "animator dump written, " + anim.layerCount + " layers, " + bones.Count + " bones";
        }

        ModLog.Info("MusketTestHooks.AnimatorDump: returns " + answer);
        return answer;
    }

    /// <summary>A relative file name lands in BepInEx/cache/GunPowdered (suites carry no PC paths).</summary>
    private static string CacheFile(string file)
    {
        string dir = Path.Combine(Paths.CachePath, "GunPowdered");
        Directory.CreateDirectory(dir);
        ModLog.Verbose("MusketTestHooks.CacheFile: " + Path.GetFileName(file));
        return Path.Combine(dir, file); // a rooted name stays as it is
    }

    private static List<string> BoneLines(Animator anim)
    {
        List<string> lines = Enumerable.Range(0, anim.isHuman ? (int)HumanBodyBones.LastBone : 0)
            .Select(b => (HumanBodyBones)b).Where(b => anim.GetBoneTransform(b) != null)
            .Select(b => BoneLine(anim, b)).ToList();
        ModLog.Verbose($"MusketTestHooks.BoneLines: returns {lines.Count} bone(s)");
        return lines;
    }

    private static string BoneLine(Animator anim, HumanBodyBones b)
    {
        Transform bone = anim.GetBoneTransform(b);
        string path = bone.name;
        for (Transform up = bone.parent; up != null && up != anim.transform; up = up.parent)
        {
            path = up.name + "/" + path;
        }

        string line = $"  {b} = {path} local {bone.localPosition:0.000} {bone.localEulerAngles:0}";
        ModLog.Verbose($"MusketTestHooks.BoneLine: returns {line}");
        return line;
    }

    /// <summary>Plays a musket action on the local player's arms (hold / fire / reload) and returns what the rig
    /// reports.</summary>
    [TestHook("GunPowdered.musketAction")]
    private static string Action(string action)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.Action(action={action})");
        }

        Player p = Player.m_localPlayer;
        MusketRig rig = p != null ? p.GetComponent<MusketRig>() : null;
        if (rig == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("MusketTestHooks.Action: returns \"no musket rig\" because rig == null (line 155)");
            }

            return "no musket rig";
        }

        if (!Enum.TryParse(action, true, out MusketAction a))
        {
            string actionResult = "unknown action " + action;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"MusketTestHooks.Action: returns {actionResult} because !System.Enum.TryParse(action, true, out " +
                        $"GunPowdered.Features.Musket.Domain.MusketAction a) (line 156)");
            }

            return actionResult;
        }

        rig.Play(a);
        string actionValue = "playing " + rig.CurrentAction;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.Action: returns {actionValue} (line 158)");
        }

        return actionValue;
    }
}
