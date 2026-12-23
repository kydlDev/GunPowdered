// AsksvinHarness.cs - The harness state of one Asksvin (D-063, D-116): whether it wears the harness (ZDO, ...

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GunPowdered.Bootstrap;
using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Domain;
using KydlCore.Common;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     The harness state of one Asksvin (D-063, D-116): whether it wears the harness (ZDO, kept over relogs), putting
///     it on (owner RPC), dropping it with the saddle or on death, and the harness model, which shows only while a
///     Mobile Cannon is hitched (the towing cannon calls ShowHitched every frame). Added to every Asksvin by
///     AsksvinHarnessPatch.
/// </summary>
internal sealed partial class AsksvinHarness : MonoBehaviour
{
    internal const string AnimalPrefab = "Asksvin", KeyHarness = "gp_harness", KeyTowKey = "gp_tow_key";
    private const string RpcOn = "GP_HarnessOn", VisualName = "gp_harness_model", HookName = "CannonHook";

    // T-009i (second try): moving the whole rigid model with the saddle bone swung the parts 2-3.5 m behind the saddle
    // (spreader, chain, hook ring) far off the cannon whenever the spine bent (the idle pose). The model is now skinned
    // at run time to two bones: the saddle's spine bone and the animal's root. Everything in front of the trace anchors
    // rides the saddle bone, everything behind the spreader stays on the root (where the cannon's tow joint pulls:
    // AsksvinHarness.HookLocal), and the traces blend between the two along their length, so they stretch instead of
    // tearing apart.
    internal const string SaddleBone = "Bone.019";
    private const float FrontFallback = -1.0f, RearFallback = -2.55f, HookRingRadius = 0.07f;
    private static readonly Vector3 HookFallback = new(0f, 0.395f, -3.5f);
    private static Vector3? _hook;

    private readonly List<KeyValuePair<SkinnedMeshRenderer, int>>
        _tails = new(); // D-143: each skinned harness mesh and its rearmost vertex

    private Mesh _baked;

    // Fourth bone (D-143): the root moved by the tow ring's offset from the rest hook, the animal's own turn. The
    // spreader and the chain's start ride it and the traces fade into it, so where the hook follows the ground down a
    // slope (MobileCannonTow.HookNow) the harness end goes down with the cart's tip instead of staying at the level
    // body's height with the chain hanging 2-3 m down to the ring (a14slope4).
    private Transform _dropBone;

    private float _front, _rear;

    // Third bone: the chain's end and the hook ring ride the cannon's tow ring itself (between the clevis plates, on
    // the pin), so they stay connected whatever the tow joint's sag or the animal's pose; the chain blends from the
    // spreader (root) to the ring.
    private Transform _hookBone, _towRing;

    private float _ringLogAt = -99f;

    // T-009i: the saddle is skinned to a spine bone that moves with the animation, the harness model is a rigid copy
    // under the animal's root: its straps then hung away from the saddle. The model now rides with the saddle's bone:
    // its rest pose (under the root) is carried by the same matrix that moves the saddle mesh from its rest pose to its
    // current pose.
    private SkinnedMeshRenderer _saddle;
    private int _saddleBone = -1;
    private bool _saddleSearched;
    private float _shownUntil;
    private GameObject _visual;

    internal bool Harnessed => View != null && View.IsValid() && View.GetZDO().GetBool(KeyHarness);

    /// <summary>
    ///     The harness's own random key (ZDO, set when it is put on). A towing cannon stores this key, not the ZDOID:
    ///     the game gives every ZDO a new id when a world loads (lab a8relog1: 68212842:33848 became 1:28668), so only
    ///     the key finds the same Asksvin after a relog.
    /// </summary>
    internal long TowKey => View != null && View.IsValid() ? View.GetZDO().GetLong(KeyTowKey) : 0L;

    internal Character Animal { get; private set; }

    internal ZNetView View { get; private set; }

    /// <summary>
    ///     Where the tow chain ends behind the tail, in the Asksvin's own space (the empty CannonHook of Harness.fbx;
    ///     D-068 fallback).
    /// </summary>
    internal static Vector3 HookLocal
    {
        get
        {
            if (_hook == null)
            {
                Transform model = Model();
                Transform hook = model != null ? Find(model, HookName) : null;
                _hook = hook != null ? model.InverseTransformPoint(hook.position) : HookFallback;
                ModLog.Verbose("AsksvinHarness: tow hook at " + _hook.Value.ToString("0.000") +
                               (hook != null ? " (CannonHook of the bundle model)" : " (fallback)"));
            }

            return _hook.Value;
        }
    }

    internal bool ModelShown => _visual != null && _visual.activeSelf;

    private void Awake()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinHarness.Awake - tick {System.Environment.TickCount}");
        }

        View = GetComponent<ZNetView>();
        Animal = GetComponent<Character>();
        if (View != null && View.IsValid())
        {
            View.Register(RpcOn, RPC_On);
        }

        if (Animal != null)
        {
            Animal.m_onDeath = (Action)Delegate.Combine(Animal.m_onDeath, new Action(OnDeath));
        }
    }

    private void LateUpdate()
    {
        bool show = Time.time < _shownUntil;
        if (show && _visual == null)
        {
            _visual = MakeVisual();
        }

        if (_visual != null && _visual.activeSelf != show)
        {
            _visual.SetActive(show);
        }

        if (show && _visual != null)
        {
            FollowSaddle();
            FollowRing();
        }

        if (show)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("asksvin-harness-" + GetInstanceID(), 10d,
                    "AsksvinHarness: " + name + " towing, harness model " + (_visual != null) + ", harnessed "
                        + Harnessed);
            }
        }
    }

    /// <summary>
    ///     Asks the animal's owner to put the harness on. Expected outcome: the ZDO flag is set on the owner (the item
    ///     is taken by the caller).
    /// </summary>
    internal void PutOn()
    {
        if (RuleLog.Due("AsksvinHarness.PutOn", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.PutOn", RuleLog.StatusSeconds,
                $"AsksvinHarness.PutOn: tick {System.Environment.TickCount}");
        }

        View.InvokeRPC(RpcOn);
    }

    private void RPC_On(long sender)
    {
        if (!View.IsOwner() || Harnessed)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"AsksvinHarness.RPC_On: returns because !_nview.IsOwner() || Harnessed (line 68) - " +
                    $"sender={RuleLog.Shown(sender)}");
            }

            return;
        }

        View.GetZDO().Set(KeyHarness, true);
        if (TowKey == 0L)
        {
            View.GetZDO().Set(KeyTowKey, NewKey());
        }

        ModLog.Info("AsksvinHarness: harness on " + name + ", tow key " + TowKey);
    }

    /// <summary>
    ///     Takes the harness off and drops it as an item beside the animal (with the saddle or on death). Expected
    ///     outcome: true when one was dropped.
    /// </summary>
    internal bool Drop()
    {
        if (!Harnessed)
        {
            if (RuleLog.Due("AsksvinHarness.Drop:77", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarness.Drop:77", RuleLog.StatusSeconds,
                    $"AsksvinHarness.Drop: returns false because !Harnessed (line 77) - tick " +
                        $"{System.Environment.TickCount}");
            }

            return false;
        }

        View.GetZDO().Set(KeyHarness, false);
        MobileCannonTow.AnimalGone(TowKey,
            Animal != null && Animal.IsDead() ? "the towing Asksvin died" : "the harness came off with the saddle");
        GameObject prefab = ZNetScene.instance != null
            ? ZNetScene.instance.GetPrefab(GunPowderedPrefabs.AsksvinHarness)
            : null;
        if (prefab != null)
        {
            Instantiate(prefab, transform.position + Vector3.up * 1.2f, Quaternion.identity);
        }

        ModLog.Info("AsksvinHarness: harness dropped by " + name +
                    (prefab == null ? " (no prefab, nothing spawned)" : ""));
        return true;
    }

    private static long NewKey()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinHarness.NewKey - tick {System.Environment.TickCount}");
        }

        long key = 0L;
        while (key == 0L)
        {
            key = ((long)Random.Range(int.MinValue, int.MaxValue) << 32) ^
                  (uint)Random.Range(int.MinValue, int.MaxValue);
        }

        long newKey = key;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinHarness.NewKey: returns {newKey} (line 91)");
        }

        return newKey;
    }

    /// <summary>The loaded, harnessed Asksvin with this tow key. Expected outcome: it, or null when none is loaded
    /// here.</summary>
    internal static AsksvinHarness WithKey(long key)
    {
        if (RuleLog.Due("AsksvinHarness.WithKey", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.WithKey", RuleLog.StatusSeconds,
                $"AsksvinHarness.WithKey(key={RuleLog.Shown(key)})");
        }

        if (key == 0L)
        {
            if (RuleLog.Due("AsksvinHarness.WithKey:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarness.WithKey:1", RuleLog.StatusSeconds,
                    $"AsksvinHarness.WithKey: returns null because key == 0L - key={RuleLog.Shown(key)}");
            }

            return null;
        }

        foreach (Character c in Character.GetAllCharacters())
        {
            AsksvinHarness h = c != null ? c.GetComponent<AsksvinHarness>() : null;
            if (h != null && h.TowKey == key)
            {
                AsksvinHarness withKey = h;
                if (RuleLog.Due("AsksvinHarness.WithKey:102", RuleLog.StatusSeconds))
                {
                    ModLog.Every("AsksvinHarness.WithKey:102", RuleLog.StatusSeconds,
                        $"AsksvinHarness.WithKey: returns {withKey} because h != null && h.TowKey == key (line 102)");
                }

                return withKey;
            }
        }

        if (RuleLog.Due("AsksvinHarness.WithKey:104", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.WithKey:104", RuleLog.StatusSeconds,
                $"AsksvinHarness.WithKey: returns null (line 104) - key={RuleLog.Shown(key)}");
        }

        return null;
    }

    private void OnDeath()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinHarness.OnDeath - tick {System.Environment.TickCount}");
        }

        if (View != null && View.IsValid() && View.IsOwner())
        {
            Drop();
        }
    }

    /// <summary>Called every frame by a towing cannon: the harness model shows for half a second more.</summary>
    internal void ShowHitched(Transform ring)
    {
        if (RuleLog.Due("AsksvinHarness.ShowHitched", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.ShowHitched", RuleLog.StatusSeconds,
                $"AsksvinHarness.ShowHitched: ring={RuleLog.Shown(ring)}");
        }

        _shownUntil = Time.time + 0.5f;
        _towRing = ring;
    }

    private void FollowRing()
    {
        if (_hookBone == null)
        {
            if (RuleLog.Due("AsksvinHarness.FollowRing:155", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarness.FollowRing:155", RuleLog.StatusSeconds,
                    $"AsksvinHarness.FollowRing: returns because _hookBone == null (line 155) - " +
                        $"_hookBone={RuleLog.Shown(_hookBone)}");
            }

            return;
        }

        if (_towRing != null)
        {
            Transform cannon = _towRing.parent != null ? _towRing.parent : _towRing;
            _hookBone.SetPositionAndRotation(_towRing.position, cannon.rotation);
            if (_dropBone != null)
            {
                _dropBone.SetPositionAndRotation(
                    transform.position + (_towRing.position - transform.TransformPoint(HookLocal)), transform.rotation);
            }
        }
        else
        {
            _hookBone.localPosition = HookLocal;
            _hookBone.localRotation = Quaternion.identity;
            if (_dropBone != null)
            {
                _dropBone.localPosition = Vector3.zero;
                _dropBone.localRotation = Quaternion.identity;
            }
        }

        if (Time.time - _ringLogAt < 10f)
        {
            if (RuleLog.Due("AsksvinHarness.FollowRing:168", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarness.FollowRing:168", RuleLog.StatusSeconds,
                    $"AsksvinHarness.FollowRing: returns because Time.time - _ringLogAt < 10f (line 168) - tick " +
                        $"{System.Environment.TickCount}");
            }

            return;
        }

        _ringLogAt = Time.time;
        ModLog.Info("AsksvinHarness: " + name + " hook ring on the cannon's tow ring " + (_towRing != null) + ", " +
                    (_hookBone.localPosition - HookLocal).magnitude.ToString("0.000")
                    + " m from the rest hook (the joint's sag and swing, now shown by the chain), " + SkinReport());
    }

    /// <summary>
    ///     Diagnostics: where the rest hook ring and the saddle-carried hook ring would be now, and how far apart (the
    ///     old rigid follow error).
    /// </summary>
    internal string SkinReport()
    {
        if (RuleLog.Due("AsksvinHarness.SkinReport", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.SkinReport", RuleLog.StatusSeconds,
                $"AsksvinHarness.SkinReport - tick {System.Environment.TickCount}");
        }

        if (_saddle == null || _saddleBone < 0)
        {
            if (RuleLog.Due("AsksvinHarness.SkinReport:2", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarness.SkinReport:2", RuleLog.StatusSeconds,
                    $"AsksvinHarness.SkinReport: returns 'harness skin: no saddle bone' because _saddle == null || " +
                        $"_saddleBone < 0 - _saddle={RuleLog.Shown(_saddle)}");
            }

            return "harness skin: no saddle bone";
        }

        Matrix4x4 pose = _saddle.bones[_saddleBone].localToWorldMatrix * _saddle.sharedMesh.bindposes[_saddleBone] *
                         _saddle.transform.worldToLocalMatrix;
        Vector3 hook = transform.TransformPoint(HookLocal);
        Vector3 front = transform.TransformPoint(new Vector3(0f, 1.0f, _front));
        string skinReportResult = "harness skin: saddle bone moves the trace anchors by " +
               (pose.MultiplyPoint3x4(front) - front).magnitude.ToString("0.000") +
               " m, would have moved the hook ring by "
               + (pose.MultiplyPoint3x4(hook) - hook).magnitude.ToString("0.000") +
               " m (the rear now stays on the root), blend z " + _front.ToString("0.00") + " .. " +
               _rear.ToString("0.00");
        if (RuleLog.Due("AsksvinHarness.SkinReport:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.SkinReport:3", RuleLog.StatusSeconds,
                $"AsksvinHarness.SkinReport: returns {RuleLog.Shown(skinReportResult)}");
        }

        return skinReportResult;
    }

    /// <summary>
    ///     D-143 diagnostics (user: uphill the cart's tip sits higher than the harness end): the tow ring (cart tip),
    ///     the joint's hook point (HookLocal on the upright root) and the drawn spreader (its rest point carried by the
    ///     saddle's spine bone, as the skin draws it) in world space, their height differences, and how much the spine
    ///     bone is pitched against the root. Returns one line.
    /// </summary>
    internal string AlignReport(Vector3 ring)
    {
        if (RuleLog.Due("AsksvinHarness.AlignReport", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.AlignReport", RuleLog.StatusSeconds,
                $"AsksvinHarness.AlignReport(ring={RuleLog.Shown(ring)})");
        }

        Vector3 hook = transform.TransformPoint(HookLocal);
        Transform spreader = _visual != null ? Find(_visual.transform, "SpreaderCentre") : null;
        if (_saddle == null || _saddleBone < 0 || spreader == null)
        {
            string early =
                $"align: ring {ring:0.00}, hook {hook:0.00} (ring - hook dy {ring.y - hook.y:0.00} m), no saddle " +
                    $"bone / spreader yet";
            if (RuleLog.Due("AsksvinHarness.AlignReport:early", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarness.AlignReport:early", RuleLog.StatusSeconds,
                    "AsksvinHarness.AlignReport: no saddle bone or spreader - returns " + early);
            }

            return early;
        }

        Transform bone = _saddle.bones[_saddleBone];
        Matrix4x4 pose = bone.localToWorldMatrix * _saddle.sharedMesh.bindposes[_saddleBone] *
                         _saddle.transform.worldToLocalMatrix;
        Vector3 drawn = pose.MultiplyPoint3x4(spreader.position);
        float bonePitch = Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.forward, transform.right),
            Vector3.ProjectOnPlane(pose.MultiplyVector(transform.forward), transform.right), transform.right);
        float rootPitch = Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.forward, Vector3.up),
            transform.forward, transform.right);
        string report =
            $"align: ring {ring:0.00}, hook {hook:0.00}, spreader drawn {drawn:0.00} (rest " +
                $"{spreader.position:0.00}); ring - spreader dy {ring.y - drawn.y:0.00} m, ring - hook dy " +
                $"{ring.y - hook.y:0.00} m, hook - spreader {(hook - drawn).magnitude:0.00} m; root pitch " +
                $"{rootPitch:0} deg, saddle-bone pitch against the root {bonePitch:0} deg";
        report += TailReport(ring);
        if (RuleLog.Due("AsksvinHarness.AlignReport:end", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.AlignReport:end", RuleLog.StatusSeconds, "AsksvinHarness.AlignReport: returns "
                + report);
        }

        return report;
    }
}

/// <summary>
///     The Asksvin's body and saddle skin (rest positions in the root's space, bone names, weights), exported from the
///     ripped prefab: the live meshes are not readable.
/// </summary>
internal static class DonorFile
{
    internal const string AssetName = "AsksvinSkinDonor";
    internal static string[] Bones { get; set; }
    internal static Vector3[] Points { get; set; }
    internal static BoneWeight[] Weights { get; set; }
    private static bool _tried;

    internal static bool Load()
    {
        if (_tried)
        {
            bool load = Points != null;
            if (RuleLog.Due("DonorFile.Load:402", RuleLog.StatusSeconds))
            {
                ModLog.Every("DonorFile.Load:402", RuleLog.StatusSeconds,
                    $"DonorFile.Load: returns {load} because _tried (line 402)");
            }

            return load;
        }

        _tried = true;
        TextAsset text = Plugin.Bundle != null ? Plugin.Bundle.LoadAsset<TextAsset>(AssetName) : null;
        if (text == null)
        {
            ModLog.Warn("AsksvinHarness: no " + AssetName + " in the bundle");
            return false;
        }

        var pts = new List<Vector3>();
        var ws = new List<BoneWeight>();
        CultureInfo ci = CultureInfo.InvariantCulture;
        foreach (string raw in text.text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#')
            {
                if (RuleLog.Due("DonorFile.Load:412", RuleLog.StatusSeconds))
                {
                    ModLog.Every("DonorFile.Load:412", RuleLog.StatusSeconds,
                        "DonorFile.Load: skips to the next item (continue) because line.Length == 0 || line[0] == " +
                            "'#' (line 412)");
                }

                continue;
            }

            string[] f = line.Split(' ');
            if (f[0] == "bones")
            {
                Bones = new string[f.Length - 1];
                Array.Copy(f, 1, Bones, 0, Bones.Length);
                if (RuleLog.Due("DonorFile.Load:414", RuleLog.StatusSeconds))
                {
                    ModLog.Every("DonorFile.Load:414", RuleLog.StatusSeconds,
                        $"DonorFile.Load: skips to the next item (continue) because f[0] == \"bones\" (line 414) - " +
                            $"f={RuleLog.Shown(f)}");
                }

                continue;
            }

            if (f.Length < 11)
            {
                if (RuleLog.Due("DonorFile.Load:415", RuleLog.StatusSeconds))
                {
                    ModLog.Every("DonorFile.Load:415", RuleLog.StatusSeconds,
                        $"DonorFile.Load: skips to the next item (continue) because f.Length < 11 (line 415) - tick " +
                            $"{System.Environment.TickCount}");
                }

                continue;
            }

            pts.Add(new Vector3(float.Parse(f[0], ci), float.Parse(f[1], ci), float.Parse(f[2], ci)));
            ws.Add(new BoneWeight
            {
                boneIndex0 = int.Parse(f[3], ci), weight0 = float.Parse(f[4], ci), boneIndex1 = int.Parse(f[5], ci),
                weight1 = float.Parse(f[6], ci),
                boneIndex2 = int.Parse(f[7], ci), weight2 = float.Parse(f[8], ci), boneIndex3 = int.Parse(f[9], ci),
                weight3 = float.Parse(f[10], ci)
            });
        }

        if (Bones == null || pts.Count == 0)
        {
            if (RuleLog.Due("DonorFile.Load:423", RuleLog.StatusSeconds))
            {
                ModLog.Every("DonorFile.Load:423", RuleLog.StatusSeconds,
                    $"DonorFile.Load: returns false because Bones == null || pts.Count == 0 (line 423) - tick " +
                        $"{System.Environment.TickCount}");
            }

            return false;
        }

        Points = pts.ToArray();
        Weights = ws.ToArray();
        ModLog.Info("AsksvinHarness: skin donor file " + Points.Length + " vertices, " + Bones.Length + " bones");
        return true;
    }
}

/// <summary>
///     The animal's skinned vertices at rest (world), with their bone weights re-indexed into the harness's bone list,
///     in a coarse grid for nearest lookups.
/// </summary>
internal sealed class SkinDonor
{
    private const float Cell = 0.15f;
    private readonly Dictionary<Vector3Int, List<int>> _grid = new();
    private readonly List<Vector3> _points = new();
    private readonly List<BoneWeight> _weights = new();

    private static Vector3Int Key(Vector3 p)
    {
        Vector3Int keyResult = new Vector3Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell),
            Mathf.FloorToInt(p.z / Cell));
        if (RuleLog.Due("SkinDonor.Key:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.Key:5", RuleLog.StatusSeconds,
                $"SkinDonor.Key: returns {RuleLog.Shown(keyResult)}");
        }

        return keyResult;
    }

    internal void Add(Vector3[] vertices, BoneWeight[] weights, int[] map, Matrix4x4 toWorld)
    {
        if (RuleLog.Due("SkinDonor.Add", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.Add", RuleLog.StatusSeconds,
                $"SkinDonor.Add(vertices={RuleLog.Shown(vertices)}, weights={RuleLog.Shown(weights)}, " +
                    $"map={RuleLog.Shown(map)}, toWorld={RuleLog.Shown(toWorld)})");
        }

        if (vertices == null || weights == null || weights.Length != vertices.Length)
        {
            if (RuleLog.Due("SkinDonor.Add:7", RuleLog.StatusSeconds))
            {
                ModLog.Every("SkinDonor.Add:7", RuleLog.StatusSeconds,
                    $"SkinDonor.Add: returns because vertices == null || weights == null || weights.Length != " +
                        $"vertices.Length - vertices={RuleLog.Shown(vertices)}, weights={RuleLog.Shown(weights)}, " +
                        $"map={RuleLog.Shown(map)}, toWorld={RuleLog.Shown(toWorld)}");
            }

            return;
        }

        for (int i = 0; i < vertices.Length; i++)
        {
            BoneWeight w = weights[i];
            w.boneIndex0 = map[w.boneIndex0];
            w.boneIndex1 = map[w.boneIndex1];
            w.boneIndex2 = map[w.boneIndex2];
            w.boneIndex3 = map[w.boneIndex3];
            Vector3 p = toWorld.MultiplyPoint3x4(vertices[i]);
            _points.Add(p);
            _weights.Add(w);
            List<int> list;
            Vector3Int k = Key(p);
            if (!_grid.TryGetValue(k, out list))
            {
                _grid[k] = list = new List<int>();
            }

            list.Add(_points.Count - 1);
        }
    }

    /// <summary>
    ///     The weights of the nearest donor vertex (searched out to 4 cells, 0.6 m). Expected outcome: true with its
    ///     distance, false when none is that close.
    /// </summary>
    internal bool Nearest(Vector3 p, out BoneWeight weight, out float distance)
    {
        if (RuleLog.Due("SkinDonor.Nearest", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.Nearest", RuleLog.StatusSeconds, $"SkinDonor.Nearest(p={RuleLog.Shown(p)})");
        }

        weight = default;
        distance = float.MaxValue;
        int best = -1;
        Vector3Int k = Key(p);
        for (int r = 1; r <= 4 && best < 0; r++)
        {
            for (int x = -r; x <= r; x++)
            {
                for (int y = -r; y <= r; y++)
                {
                    for (int z = -r; z <= r; z++)
                    {
                        List<int> list;
                        if (!_grid.TryGetValue(new Vector3Int(k.x + x, k.y + y, k.z + z), out list))
                        {
                            if (RuleLog.Due("SkinDonor.Nearest:473", RuleLog.StatusSeconds))
                            {
                                ModLog.Every("SkinDonor.Nearest:473", RuleLog.StatusSeconds,
                                    $"SkinDonor.Nearest: skips to the next item (continue) because " +
                                        $"!_grid.TryGetValue(new Vector3Int(k.x + x, k.y + y, k.z + z), out list) " +
                                        $"(line 473) - p={RuleLog.Shown(p)}");
                            }

                            continue;
                        }

                        foreach (int i in list)
                        {
                            float d = (_points[i] - p).sqrMagnitude;
                            if (d < distance)
                            {
                                distance = d;
                                best = i;
                            }
                        }
                    }
                }
            }
        }

        if (best < 0)
        {
            if (RuleLog.Due("SkinDonor.Nearest:480", RuleLog.StatusSeconds))
            {
                ModLog.Every("SkinDonor.Nearest:480", RuleLog.StatusSeconds,
                    $"SkinDonor.Nearest: returns false because best < 0 (line 480) - p={RuleLog.Shown(p)}");
            }

            return false;
        }

        distance = Mathf.Sqrt(distance);
        weight = _weights[best];
        if (RuleLog.Due("SkinDonor.Nearest:483", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.Nearest:483", RuleLog.StatusSeconds,
                $"SkinDonor.Nearest: returns true (line 483) - p={RuleLog.Shown(p)}");
        }

        return true;
    }

    /// <summary>
    ///     The donor's weights scaled by <paramref name="share" />, the rest on the root bone; four strongest kept and
    ///     normalised.
    /// </summary>
    internal static BoneWeight Blend(BoneWeight body, float share, int root)
    {
        if (RuleLog.Due("SkinDonor.Blend", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.Blend", RuleLog.StatusSeconds,
                $"SkinDonor.Blend(body={RuleLog.Shown(body)}, share={RuleLog.Shown(share)}, " +
                    $"root={RuleLog.Shown(root)})");
        }

        int[] idx = new[] { body.boneIndex0, body.boneIndex1, body.boneIndex2, body.boneIndex3, root };
        float[] wt = new[]
            { body.weight0 * share, body.weight1 * share, body.weight2 * share, body.weight3 * share, 1f - share };
        for (int i = 0; i < 5; i++)
        {
            for (int j = i + 1; j < 5; j++)
            {
                if (idx[j] == idx[i] && wt[j] > 0f)
                {
                    wt[i] += wt[j];
                    wt[j] = 0f;
                }
            }
        }

        Array.Sort(wt, idx);
        Array.Reverse(wt);
        Array.Reverse(idx);
        float sum = wt[0] + wt[1] + wt[2] + wt[3];
        if (sum <= 0f)
        {
            var blendResult = new BoneWeight { boneIndex0 = root, weight0 = 1f };
            if (RuleLog.Due("SkinDonor.Blend:499", RuleLog.StatusSeconds))
            {
                ModLog.Every("SkinDonor.Blend:499", RuleLog.StatusSeconds,
                    $"SkinDonor.Blend: returns {blendResult} because sum <= 0f (line 499)");
            }

            return blendResult;
        }

        BoneWeight blendResult2 = new BoneWeight
        {
            boneIndex0 = idx[0], weight0 = wt[0] / sum, boneIndex1 = idx[1], weight1 = wt[1] / sum,
            boneIndex2 = idx[2], weight2 = wt[2] / sum, boneIndex3 = idx[3], weight3 = wt[3] / sum
        };
        if (RuleLog.Due("SkinDonor.Blend:8", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.Blend:8", RuleLog.StatusSeconds,
                $"SkinDonor.Blend: returns {RuleLog.Shown(blendResult2)}");
        }

        return blendResult2;
    }
}
