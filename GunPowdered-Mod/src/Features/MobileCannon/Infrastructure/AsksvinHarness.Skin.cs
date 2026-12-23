// AsksvinHarness.Skin.cs - skins the harness model to the animal, so the straps bend with the saddle and the hide

using GunPowdered.Integrations.Valheim;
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

internal sealed partial class AsksvinHarness
{
    private const float ShortestSpan = 0.2f;

    /// <summary>Once per harness model: finds the saddle and skins every harness mesh to the animal's bones.</summary>
    private void FollowSaddle()
    {
        bool first = !_saddleSearched;
        _saddleSearched = true;
        if (first)
        {
            _saddle = SaddleSkin();
            if (_saddle != null)
            {
                SkinHarness();
            }
            else
            {
                ModLog.Info("AsksvinHarness: " + name +
                            " no saddle skin found, the harness model stays on the root");
            }
        }

        if (RuleLog.Due("AsksvinHarness.FollowSaddle", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.FollowSaddle", RuleLog.StatusSeconds,
                $"AsksvinHarness.FollowSaddle: first call {first}, saddle {_saddle != null}");
        }
    }

    private SkinnedMeshRenderer SaddleSkin()
    {
        SkinnedMeshRenderer found = null;
        foreach (SkinnedMeshRenderer s in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (s.name == "Sadel" && HasBones(s))
            {
                found = s;
            }
        }

        ModLog.Verbose($"AsksvinHarness.SaddleSkin: returns {(found != null ? found.name : "none")}");
        return found;
    }

    private static bool HasBones(SkinnedMeshRenderer s)
    {
        bool has = s != null && s.sharedMesh != null && s.bones != null && s.bones.Length > 0;
        ModLog.Verbose($"AsksvinHarness.HasBones: {(s != null ? s.name : "none")}, returns {has}");
        return has;
    }

    private void SkinHarness()
    {
        Transform[] bones = _saddle.bones;
        _saddleBone = SaddleBoneIndex(bones);
        MeasureStraps();
        MakeFollowers();
        var work = new SkinWork();
        CollectAnimalSkins(work);
        if (work.Donors == 0 && DonorFile.Load())
        {
            UseDonorFile(work);
        }

        ListBones(work, bones[_saddleBone]);
        foreach (MeshFilter mf in _visual.GetComponentsInChildren<MeshFilter>(true))
        {
            SkinMesh(work, mf);
        }

        string unreadable = work.Unreadable.Length > 0 ? " (not readable: " + work.Unreadable.Trim() + ")" : "";
        ModLog.Info($"AsksvinHarness: {name} harness skinned: {work.Skinned} meshes ({work.Kept} kept rigid), " +
                    $"{work.AllBones.Length} bones from {work.Donors} animal skins{unreadable}, {work.Copied} strap " +
                    $"vertices took the weights of the nearest saddle/hide vertex (farthest {work.Farthest:0.000} " +
                    $"m), fallback bone {bones[_saddleBone].name}; {SkinReport()}");
    }

    private static int SaddleBoneIndex(Transform[] bones)
    {
        int index = 0;
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] != null && bones[i].name == SaddleBone)
            {
                index = i;
            }
        }

        ModLog.Verbose($"AsksvinHarness.SaddleBoneIndex: {bones.Length} bones, returns {index}");
        return index;
    }

    /// <summary>Where the straps leave the saddle (front) and reach the spreader (rear), along the animal.</summary>
    private void MeasureStraps()
    {
        Transform anchor = PrefabParts.FindChild(_visual.transform, "TraceAnchorL"),
            spreader = PrefabParts.FindChild(_visual.transform, "SpreaderCentre");
        _front = anchor != null ? transform.InverseTransformPoint(anchor.position).z : FrontFallback;
        _rear = spreader != null ? transform.InverseTransformPoint(spreader.position).z : RearFallback;
        if (_front - _rear < ShortestSpan)
        {
            _front = FrontFallback;
            _rear = RearFallback;
        }

        ModLog.Verbose($"AsksvinHarness.MeasureStraps: front {_front:0.00}, rear {_rear:0.00}");
    }

    private void MakeFollowers()
    {
        _hookBone = new GameObject("gp_hook_follow").transform;
        _hookBone.SetParent(transform, false);
        _hookBone.localPosition = HookLocal;
        _hookBone.localRotation = Quaternion.identity;
        _dropBone = new GameObject("gp_drop_follow").transform;
        _dropBone.SetParent(transform, false);
        ModLog.Verbose($"AsksvinHarness.MakeFollowers: hook follower at {HookLocal:0.00}");
    }

    /// <summary>
    ///     Bone list: every bone of the animal's skins (saddle and body). The straps take the skin weights of the
    ///     nearest saddle / body vertex, so they bend with the animal exactly as the saddle and the hide under them do
    ///     (T-009i, third try).
    /// </summary>
    private void CollectAnimalSkins(SkinWork work)
    {
        foreach (SkinnedMeshRenderer s in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (HasBones(s) && !s.transform.IsChildOf(_visual.transform))
            {
                CollectSkin(work, s);
            }
        }

        ModLog.Verbose($"AsksvinHarness.CollectAnimalSkins: {work.Bones.Count} bones, {work.Donors} readable skins");
    }

    private static void CollectSkin(SkinWork work, SkinnedMeshRenderer s)
    {
        int[] map = new int[s.bones.Length];
        Matrix4x4[] bindposes = s.sharedMesh.bindposes; // readable even when the vertices are not
        for (int b = 0; b < s.bones.Length; b++)
        {
            int at = work.Bones.IndexOf(s.bones[b]);
            if (at < 0 && s.bones[b] != null && b < bindposes.Length)
            {
                at = work.AddBone(s.bones[b], bindposes[b] * s.transform.worldToLocalMatrix);
            }

            map[b] = Mathf.Max(0, at);
        }

        bool readable = s.sharedMesh.isReadable;
        if (readable)
        {
            work.Donor.Add(s.sharedMesh.vertices, s.sharedMesh.boneWeights, map, s.transform.localToWorldMatrix);
            work.Donors++;
        }
        else
        {
            work.Unreadable += s.name + " ";
        }

        ModLog.Verbose($"AsksvinHarness.CollectSkin: {s.name}, {map.Length} bones, readable {readable}");
    }

    /// <summary>
    ///     The game's meshes are not readable: the same vertices and weights, exported from the ripped Asksvin
    ///     (Data/AsksvinSkinDonor.txt in the bundle).
    /// </summary>
    private void UseDonorFile(SkinWork work)
    {
        int[] map = new int[DonorFile.Bones.Length];
        int missing = 0;
        for (int b = 0; b < map.Length; b++)
        {
            string wanted = DonorFile.Bones[b];
            int at = work.Bones.FindIndex(bone => bone != null && bone.name == wanted);
            missing += at < 0 ? 1 : 0;
            map[b] = Mathf.Max(0, at);
        }

        work.Donor.Add(DonorFile.Points, DonorFile.Weights, map, transform.localToWorldMatrix);
        work.Donors = missing == 0 ? 1 : 0;
        if (missing > 0)
        {
            ModLog.Warn("AsksvinHarness: " + missing +
                        " bones of the skin donor file are not on this Asksvin - the straps follow the saddle bone " +
                        "only");
        }
        else
        {
            work.Unreadable += "(donor file used) ";
        }

        ModLog.Verbose($"AsksvinHarness.UseDonorFile: {map.Length} bones, {missing} missing");
    }

    /// <summary>The saddle's bone, then the root and the two followers at the end of the bone list.</summary>
    private void ListBones(SkinWork work, Transform saddleBone)
    {
        work.Saddle = work.Bones.IndexOf(saddleBone);
        if (work.Saddle < 0)
        {
            work.Saddle = work.AddBone(saddleBone,
                _saddle.sharedMesh.bindposes[_saddleBone] * _saddle.transform.worldToLocalMatrix);
        }

        work.AnimalBones = work.Bones.Count;
        var all = new List<Transform>(work.Bones) { transform, _hookBone, _dropBone };
        work.AllBones = all.ToArray();
        ModLog.Verbose($"AsksvinHarness.ListBones: saddle bone {work.Saddle}, {work.AllBones.Length} bones");
    }

    private void SkinMesh(SkinWork work, MeshFilter mf)
    {
        MeshRenderer mr = mf.GetComponent<MeshRenderer>();
        bool usable = mf.sharedMesh != null && mr != null && mf.sharedMesh.isReadable;
        if (usable)
        {
            Matrix4x4 restWorld = mf.transform.localToWorldMatrix;
            Mesh mesh = Instantiate(mf.sharedMesh);
            mesh.name = mf.sharedMesh.name + "_skinned";
            mesh.boneWeights = StrapWeights(work, mesh.vertices, restWorld, out int tail);
            mesh.bindposes = BindPoses(work, restWorld);
            ReplaceRenderer(work, mf, mesh, tail);
            work.Skinned++;
        }
        else
        {
            work.Kept++;
        }

        ModLog.Verbose($"AsksvinHarness.SkinMesh: usable {usable}, {work.Skinned} skinned, {work.Kept} kept rigid");
    }

    /// <summary>The bone weights of every vertex; tail = the rearmost one, the chain end at the cannon's ring
    /// (D-143).</summary>
    private BoneWeight[] StrapWeights(SkinWork work, Vector3[] vertices, Matrix4x4 restWorld, out int tail)
    {
        Matrix4x4 toAnimal = transform.worldToLocalMatrix * restWorld;
        var weights = new BoneWeight[vertices.Length];
        float tailZ = float.MaxValue;
        tail = 0;
        for (int i = 0; i < vertices.Length; i++)
        {
            float z = toAnimal.MultiplyPoint3x4(vertices[i]).z;
            if (z < tailZ)
            {
                tailZ = z;
                tail = i;
            }

            float onSaddle = AsksvinTowRules.SaddleWeight(z, _front, _rear);
            weights[i] = onSaddle > 0f
                ? OnAnimal(work, restWorld.MultiplyPoint3x4(vertices[i]), onSaddle)
                : OnChain(work, z);
        }

        ModLog.Verbose($"AsksvinHarness.StrapWeights: {vertices.Length} vertices, rearmost {tail} at {tailZ:0.00}");
        return weights;
    }

    /// <summary>The spreader on the drop follower (D-143), the chain blending to the cannon's ring.</summary>
    private BoneWeight OnChain(SkinWork work, float z)
    {
        float onRing = 1f - AsksvinTowRules.SaddleWeight(z, _rear, HookLocal.z + HookRingRadius);
        var weight = new BoneWeight
        {
            boneIndex0 = work.Hook, weight0 = onRing, boneIndex1 = work.Drop, weight1 = 1f - onRing
        };
        if (RuleLog.Due("AsksvinHarness.OnChain", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.OnChain", RuleLog.StatusSeconds,
                $"AsksvinHarness.OnChain: z {z:0.00}, returns {onRing:0.00} on the ring");
        }

        return weight;
    }

    /// <summary>Straps on the hide's own weights, the traces fading to the drop follower towards the spreader
    /// (D-143).</summary>
    private static BoneWeight OnAnimal(SkinWork work, Vector3 world, float onSaddle)
    {
        BoneWeight body = default;
        float distance = 0f;
        bool near = work.Donors > 0 && work.Donor.Nearest(world, out body, out distance);
        if (near)
        {
            work.Copied++;
            work.Farthest = Mathf.Max(work.Farthest, distance);
        }
        else
        {
            body = new BoneWeight { boneIndex0 = work.Saddle, weight0 = 1f };
        }

        BoneWeight weight = SkinDonor.Blend(body, onSaddle, work.Drop);
        if (RuleLog.Due("AsksvinHarness.OnAnimal", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.OnAnimal", RuleLog.StatusSeconds,
                $"AsksvinHarness.OnAnimal: share {onSaddle:0.00}, returns the weights of a skin vertex {near}");
        }

        return weight;
    }

    private Matrix4x4[] BindPoses(SkinWork work, Matrix4x4 restWorld)
    {
        var bind = new Matrix4x4[work.AllBones.Length];
        for (int b = 0; b < work.AnimalBones; b++)
        {
            bind[b] = work.Binds[b] * restWorld;
        }

        bind[work.Root] = transform.worldToLocalMatrix * restWorld;
        bind[work.Hook] = _hookBone.worldToLocalMatrix * restWorld;
        bind[work.Drop] = _dropBone.worldToLocalMatrix * restWorld;
        ModLog.Verbose($"AsksvinHarness.BindPoses: returns {bind.Length} poses");
        return bind;
    }

    private void ReplaceRenderer(SkinWork work, MeshFilter mf, Mesh mesh, int tail)
    {
        MeshRenderer mr = mf.GetComponent<MeshRenderer>();
        Material[] mats = mr.sharedMaterials;
        GameObject go = mf.gameObject;
        DestroyImmediate(mr);
        DestroyImmediate(mf);
        SkinnedMeshRenderer smr = go.AddComponent<SkinnedMeshRenderer>();
        smr.sharedMesh = mesh;
        smr.sharedMaterials = mats;
        smr.bones = work.AllBones;
        smr.rootBone = transform;
        smr.quality = SkinQuality.Bone4;
        smr.updateWhenOffscreen = true;
        _tails.Add(new KeyValuePair<SkinnedMeshRenderer, int>(smr, tail));
        ModLog.Verbose($"AsksvinHarness.ReplaceRenderer: {go.name} is skinned with {mats.Length} material(s)");
    }

    /// <summary>What the steps of skinning one harness hand to each other.</summary>
    private sealed class SkinWork
    {
        /// <summary>Bone bindpose * that skin's worldToLocal (world rest to bone space).</summary>
        internal readonly List<Matrix4x4> Binds = new();

        internal readonly List<Transform> Bones = new();
        internal readonly SkinDonor Donor = new();

        internal Transform[] AllBones { get; set; }
        internal int AnimalBones { get; set; }
        internal int Saddle { get; set; }
        internal int Donors { get; set; }
        internal int Skinned { get; set; }
        internal int Kept { get; set; }
        internal int Copied { get; set; }
        internal float Farthest { get; set; }
        internal string Unreadable { get; set; } = "";

        internal int Root => AnimalBones;
        internal int Hook => AnimalBones + 1;
        internal int Drop => Hook + 1;

        internal int AddBone(Transform bone, Matrix4x4 bind)
        {
            Bones.Add(bone);
            Binds.Add(bind);
            int index = Bones.Count - 1;
            ModLog.Verbose($"SkinWork.AddBone: {bone.name}, returns {index}");
            return index;
        }
    }
}
