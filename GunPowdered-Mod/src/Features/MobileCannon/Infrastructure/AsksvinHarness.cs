// AsksvinHarness.cs - The harness state of one Asksvin (D-063, D-116): whether it wears the harness (ZDO, ...

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GunPowdered.Bootstrap;
using GunPowdered.Core;
using GunPowdered.Integrations.Valheim;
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
    private const double StatusLogSeconds = 10d;
    private const float EffectHeight = 1.2f;
    private const int HalfOfLong = 32;
    private const float ShownSeconds = 0.5f;
    private const float RingLogSeconds = 10f;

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
                Transform hook = PrefabParts.FindChild(model, HookName);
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
            ModLog.Verbose($"AsksvinHarness.Awake - tick {Environment.TickCount}");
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

        if (RuleLog.IsOn() && show)
        {
            ModLog.Every("asksvin-harness-" + GetInstanceID(), StatusLogSeconds,
                "AsksvinHarness: " + name + " towing, harness model " + (_visual != null) + ", harnessed "
                + Harnessed);
        }
    }

    /// <summary>
    ///     Asks the animal's owner to put the harness on. Expected outcome: the ZDO flag is set on the owner (the item
    ///     is taken by the caller).
    /// </summary>
    internal void PutOn()
    {
        if (RuleLog.Take("AsksvinHarness.PutOn", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.PutOn", RuleLog.StatusSeconds,
                $"AsksvinHarness.PutOn: tick {Environment.TickCount}");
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
            if (RuleLog.Take("AsksvinHarness.Drop:77", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarness.Drop:77", RuleLog.StatusSeconds,
                    $"AsksvinHarness.Drop: returns false because !Harnessed (line 77) - tick {Environment.TickCount}");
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
            Instantiate(prefab, transform.position + Vector3.up * EffectHeight, Quaternion.identity);
        }

        ModLog.Info("AsksvinHarness: harness dropped by " + name +
                    (prefab == null ? " (no prefab, nothing spawned)" : ""));
        return true;
    }

    private static long NewKey()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinHarness.NewKey - tick {Environment.TickCount}");
        }

        long key = 0L;
        while (key == 0L)
        {
            key = ((long)Random.Range(int.MinValue, int.MaxValue) << HalfOfLong) ^
                  (uint)Random.Range(int.MinValue, int.MaxValue);
        }

        long newKey = key;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"AsksvinHarness.NewKey: returns {newKey} (line 91)");
        }

        return newKey;
    }

    /// <summary>
    ///     The loaded, harnessed Asksvin with this tow key. Expected outcome: it, or null when none is loaded here.
    /// </summary>
    internal static AsksvinHarness WithKey(long key)
    {
        if (RuleLog.Take("AsksvinHarness.WithKey", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.WithKey", RuleLog.StatusSeconds,
                $"AsksvinHarness.WithKey(key={RuleLog.Shown(key)})");
        }

        if (key == 0L)
        {
            if (RuleLog.Take("AsksvinHarness.WithKey:1", RuleLog.StatusSeconds))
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
                if (RuleLog.Take("AsksvinHarness.WithKey:102", RuleLog.StatusSeconds))
                {
                    ModLog.Every("AsksvinHarness.WithKey:102", RuleLog.StatusSeconds,
                        $"AsksvinHarness.WithKey: returns {withKey} because h != null && h.TowKey == key (line 102)");
                }

                return withKey;
            }
        }

        if (RuleLog.Take("AsksvinHarness.WithKey:104", RuleLog.StatusSeconds))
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
            ModLog.Verbose($"AsksvinHarness.OnDeath - tick {Environment.TickCount}");
        }

        if (View != null && View.IsValid() && View.IsOwner())
        {
            Drop();
        }
    }

    /// <summary>Called every frame by a towing cannon: the harness model shows for half a second more.</summary>
    internal void ShowHitched(Transform ring)
    {
        if (RuleLog.Take("AsksvinHarness.ShowHitched", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.ShowHitched", RuleLog.StatusSeconds,
                $"AsksvinHarness.ShowHitched: ring={RuleLog.Shown(ring)}");
        }

        _shownUntil = Time.time + ShownSeconds;
        _towRing = ring;
    }

    private void FollowRing()
    {
        if (_hookBone == null)
        {
            if (RuleLog.Take("AsksvinHarness.FollowRing:155", RuleLog.StatusSeconds))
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

        if (Time.time - _ringLogAt < RingLogSeconds)
        {
            if (RuleLog.Take("AsksvinHarness.FollowRing:168", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarness.FollowRing:168", RuleLog.StatusSeconds,
                    $"AsksvinHarness.FollowRing: returns because Time.time - _ringLogAt < 10f (line 168) - tick " +
                    $"{Environment.TickCount}");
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
        if (RuleLog.Take("AsksvinHarness.SkinReport", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.SkinReport", RuleLog.StatusSeconds,
                $"AsksvinHarness.SkinReport - tick {Environment.TickCount}");
        }

        if (_saddle == null || _saddleBone < 0)
        {
            if (RuleLog.Take("AsksvinHarness.SkinReport:2", RuleLog.StatusSeconds))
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
        if (RuleLog.Take("AsksvinHarness.SkinReport:3", RuleLog.StatusSeconds))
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
        if (RuleLog.Take("AsksvinHarness.AlignReport", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.AlignReport", RuleLog.StatusSeconds,
                $"AsksvinHarness.AlignReport(ring={RuleLog.Shown(ring)})");
        }

        Vector3 hook = transform.TransformPoint(HookLocal);
        Transform spreader = _visual != null ? PrefabParts.FindChild(_visual.transform, "SpreaderCentre") : null;
        if (_saddle == null || _saddleBone < 0 || spreader == null)
        {
            string early =
                $"align: ring {ring:0.00}, hook {hook:0.00} (ring - hook dy {ring.y - hook.y:0.00} m), no saddle " +
                $"bone / spreader yet";
            if (RuleLog.Take("AsksvinHarness.AlignReport:early", RuleLog.StatusSeconds))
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
            $"{ring.y - hook.y:0.00} m, hook - spreader {(hook - drawn).magnitude:0.00} m; root pitch {rootPitch:0} " +
            $"deg, saddle-bone pitch against the root {bonePitch:0} deg";
        report += TailReport(ring);
        if (RuleLog.Take("AsksvinHarness.AlignReport:end", RuleLog.StatusSeconds))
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
    private const int FieldsPerPoint = 11;
    private const int FieldZ = 2;
    private const int FieldBone0 = 3;
    private const int FieldWeight0 = 4;
    private const int FieldBone1 = 5;
    private const int FieldWeight1 = 6;
    private const int FieldBone2 = 7;
    private const int FieldWeight2 = 8;
    private const int FieldBone3 = 9;
    private const int FieldWeight3 = 10;

    internal const string AssetName = "AsksvinSkinDonor";
    private static bool _tried;
    internal static string[] Bones { get; set; }
    internal static Vector3[] Points { get; set; }
    internal static BoneWeight[] Weights { get; set; }

    internal static bool Load()
    {
        if (!_tried)
        {
            _tried = true;
            TextAsset text = Plugin.Bundle != null ? Plugin.Bundle.LoadAsset<TextAsset>(AssetName) : null;
            if (text != null)
            {
                Read(text.text);
            }
            else
            {
                ModLog.Warn("AsksvinHarness: no " + AssetName + " in the bundle");
            }
        }

        bool loaded = Points != null && Bones != null;
        ModLog.Verbose($"DonorFile.Load: returns {loaded}");
        return loaded;
    }

    /// <summary>One line with the bone names, then one line per vertex; empty lines and # lines are notes.</summary>
    private static void Read(string text)
    {
        var points = new List<Vector3>();
        var weights = new List<BoneWeight>();
        foreach (string[] f in text.Split('\n').Select(line => line.Trim().Split(' ')))
        {
            if (f[0] == "bones")
            {
                Bones = f.Skip(1).ToArray();
            }
            else if (f.Length >= FieldsPerPoint && !f[0].StartsWith("#", StringComparison.Ordinal))
            {
                points.Add(new Vector3(Number(f[0]), Number(f[1]), Number(f[FieldZ])));
                weights.Add(WeightOf(f));
            }
            else
            {
                // a note or an empty line
            }
        }

        if (points.Count > 0)
        {
            Points = points.ToArray();
            Weights = weights.ToArray();
        }

        ModLog.Info($"AsksvinHarness: skin donor file {points.Count} vertices, {(Bones != null ? Bones.Length : 0)} " +
                    $"bones");
    }

    private static float Number(string field)
    {
        float number = float.Parse(field, CultureInfo.InvariantCulture);
        if (RuleLog.Take("DonorFile.Number", RuleLog.StatusSeconds))
        {
            ModLog.Every("DonorFile.Number", RuleLog.StatusSeconds, $"DonorFile.Number: returns {number}");
        }

        return number;
    }

    private static BoneWeight WeightOf(string[] f)
    {
        CultureInfo ci = CultureInfo.InvariantCulture;
        var weight = new BoneWeight
        {
            boneIndex0 = int.Parse(f[FieldBone0], ci),
            weight0 = Number(f[FieldWeight0]),
            boneIndex1 = int.Parse(f[FieldBone1], ci),
            weight1 = Number(f[FieldWeight1]),
            boneIndex2 = int.Parse(f[FieldBone2], ci),
            weight2 = Number(f[FieldWeight2]),
            boneIndex3 = int.Parse(f[FieldBone3], ci),
            weight3 = Number(f[FieldWeight3])
        };
        if (RuleLog.Take("DonorFile.WeightOf", RuleLog.StatusSeconds))
        {
            ModLog.Every("DonorFile.WeightOf", RuleLog.StatusSeconds,
                $"DonorFile.WeightOf: first bone {weight.boneIndex0} with {weight.weight0}");
        }

        return weight;
    }
}

/// <summary>
///     The animal's skinned vertices at rest (world), with their bone weights re-indexed into the harness's bone list,
///     in a coarse grid for nearest lookups.
/// </summary>
internal sealed class SkinDonor
{
    private const int SearchRings = 4;
    private const int SamplePoints = 5;

    private const float Cell = 0.15f;
    private readonly Dictionary<Vector3Int, List<int>> _grid = new();
    private readonly List<Vector3> _points = new();
    private readonly List<BoneWeight> _weights = new();

    private static Vector3Int Key(Vector3 p)
    {
        var keyResult = new Vector3Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell),
            Mathf.FloorToInt(p.z / Cell));
        if (RuleLog.Take("SkinDonor.Key:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.Key:5", RuleLog.StatusSeconds,
                $"SkinDonor.Key: returns {RuleLog.Shown(keyResult)}");
        }

        return keyResult;
    }

    internal void Add(Vector3[] vertices, BoneWeight[] weights, int[] map, Matrix4x4 toWorld)
    {
        if (RuleLog.Take("SkinDonor.Add", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.Add", RuleLog.StatusSeconds,
                $"SkinDonor.Add(vertices={RuleLog.Shown(vertices)}, weights={RuleLog.Shown(weights)}, " +
                $"map={RuleLog.Shown(map)}, toWorld={RuleLog.Shown(toWorld)})");
        }

        if (vertices == null || weights == null || weights.Length != vertices.Length)
        {
            if (RuleLog.Take("SkinDonor.Add:7", RuleLog.StatusSeconds))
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
        int best = -1;
        float square = float.MaxValue;
        for (int r = 1; r <= SearchRings && best < 0; r++)
        {
            best = NearestWithin(p, r, ref square);
        }

        bool found = best >= 0;
        weight = found ? _weights[best] : default;
        distance = found ? Mathf.Sqrt(square) : float.MaxValue;
        if (RuleLog.Take("SkinDonor.Nearest", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.Nearest", RuleLog.StatusSeconds,
                $"SkinDonor.Nearest: to {p:0.00}, returns {found} at {distance:0.000} m");
        }

        return found;
    }

    /// <summary>The nearest vertex in the cells up to <paramref name="r" /> away from the point's own, or -1.</summary>
    private int NearestWithin(Vector3 p, int r, ref float square)
    {
        int best = -1;
        int side = 2 * r + 1;
        Vector3Int k = Key(p) - new Vector3Int(r, r, r);
        for (int n = 0; n < side * side * side; n++)
        {
            if (_grid.TryGetValue(k + new Vector3Int(n / (side * side), n / side % side, n % side), out List<int> cell))
            {
                foreach (int i in cell)
                {
                    float d = (_points[i] - p).sqrMagnitude;
                    best = d < square ? i : best;
                    square = Mathf.Min(square, d);
                }
            }
        }

        if (RuleLog.Take("SkinDonor.NearestWithin", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.NearestWithin", RuleLog.StatusSeconds,
                $"SkinDonor.NearestWithin: {r} cell(s) around {p:0.00}, returns {best}");
        }

        return best;
    }

    /// <summary>
    ///     The donor's weights scaled by <paramref name="share" />, the rest on the root bone; four strongest kept and
    ///     normalised.
    /// </summary>
    internal static BoneWeight Blend(BoneWeight body, float share, int root)
    {
        if (RuleLog.Take("SkinDonor.Blend", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.Blend", RuleLog.StatusSeconds,
                $"SkinDonor.Blend(body={RuleLog.Shown(body)}, share={RuleLog.Shown(share)}, " +
                $"root={RuleLog.Shown(root)})");
        }

        int[] idx = new[] { body.boneIndex0, body.boneIndex1, body.boneIndex2, body.boneIndex3, root };
        float[] wt = new[]
            { body.weight0 * share, body.weight1 * share, body.weight2 * share, body.weight3 * share, 1f - share };
        for (int i = 0; i < SamplePoints; i++)
        {
            for (int j = i + 1; j < SamplePoints; j++)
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
            if (RuleLog.Take("SkinDonor.Blend:499", RuleLog.StatusSeconds))
            {
                ModLog.Every("SkinDonor.Blend:499", RuleLog.StatusSeconds,
                    $"SkinDonor.Blend: returns {blendResult} because sum <= 0f (line 499)");
            }

            return blendResult;
        }

        var blendResult2 = new BoneWeight
        {
            boneIndex0 = idx[0],
            weight0 = wt[0] / sum,
            boneIndex1 = idx[1],
            weight1 = wt[1] / sum,
            boneIndex2 = idx[2],
            weight2 = wt[2] / sum,
            boneIndex3 = idx[3],
            weight3 = wt[3] / sum
        };
        if (RuleLog.Take("SkinDonor.Blend:8", RuleLog.StatusSeconds))
        {
            ModLog.Every("SkinDonor.Blend:8", RuleLog.StatusSeconds,
                $"SkinDonor.Blend: returns {RuleLog.Shown(blendResult2)}");
        }

        return blendResult2;
    }
}
