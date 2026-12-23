// AsksvinHarness.Part2.cs - more members of AsksvinHarness (class split: no class over 500 lines)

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
    // D-143: where the skin really draws each harness mesh's rearmost vertex (the chain end): the mesh is baked as
    // drawn this frame.
    private string TailReport(Vector3 ring)
    {
        if (RuleLog.Due("AsksvinHarness.TailReport", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.TailReport", RuleLog.StatusSeconds,
                $"AsksvinHarness.TailReport(ring={RuleLog.Shown(ring)})");
        }

        if (_baked == null)
        {
            _baked = new Mesh();
        }

        var sb = new StringBuilder();
        foreach (KeyValuePair<SkinnedMeshRenderer, int> t in _tails)
        {
            if (t.Key == null)
            {
                if (RuleLog.Due("AsksvinHarness.TailReport:221", RuleLog.StatusSeconds))
                {
                    ModLog.Every("AsksvinHarness.TailReport:221", RuleLog.StatusSeconds,
                        "AsksvinHarness.TailReport: skips to the next item (continue) because t.Key == null (line " +
                            "221)");
                }

                continue;
            }

            t.Key.BakeMesh(_baked, true);
            Vector3[] v = _baked.vertices;
            if (t.Value >= v.Length)
            {
                if (RuleLog.Due("AsksvinHarness.TailReport:224", RuleLog.StatusSeconds))
                {
                    ModLog.Every("AsksvinHarness.TailReport:224", RuleLog.StatusSeconds,
                        "AsksvinHarness.TailReport: skips to the next item (continue) because t.Value >= v.Length " +
                            "(line 224)");
                }

                continue;
            }

            Transform s = t.Key.transform;
            Vector3 drawn = Matrix4x4.TRS(s.position, s.rotation, Vector3.one).MultiplyPoint3x4(v[t.Value]);
            sb.Append(
                $"; {s.name} tail drawn {drawn:0.00} (ring - tail dy {ring.y - drawn.y:0.00} m, " +
                    $"{(ring - drawn).magnitude:0.00} m apart)");
        }

        string tails = sb.Length > 0 ? sb.ToString() : "; no skinned harness meshes";
        if (RuleLog.Due("AsksvinHarness.TailReport:end", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.TailReport:end", RuleLog.StatusSeconds, "AsksvinHarness.TailReport: returns "
                + tails);
        }

        return tails;
    }

    private void FollowSaddle()
    {
        if (_saddleSearched)
        {
            if (RuleLog.Due("AsksvinHarness.FollowSaddle:236", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarness.FollowSaddle:236", RuleLog.StatusSeconds,
                    $"AsksvinHarness.FollowSaddle: returns because _saddleSearched (line 236) - " +
                        $"_saddleSearched={RuleLog.Shown(_saddleSearched)}");
            }

            return;
        }

        _saddleSearched = true;
        foreach (SkinnedMeshRenderer s in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (s.name == "Sadel" && s.sharedMesh != null && s.bones != null && s.bones.Length > 0)
            {
                _saddle = s;
            }
        }

        if (_saddle == null)
        {
            ModLog.Info("AsksvinHarness: " + name + " no saddle skin found, the harness model stays on the root");
            return;
        }

        Transform[] bones = _saddle.bones;
        _saddleBone = 0;
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] != null && bones[i].name == SaddleBone)
            {
                _saddleBone = i;
            }
        }

        Transform anchor = Find(_visual.transform, "TraceAnchorL"),
            spreader = Find(_visual.transform, "SpreaderCentre");
        _front = anchor != null ? transform.InverseTransformPoint(anchor.position).z : FrontFallback;
        _rear = spreader != null ? transform.InverseTransformPoint(spreader.position).z : RearFallback;
        if (_front - _rear < 0.2f)
        {
            _front = FrontFallback;
            _rear = RearFallback;
        }

        var hookGo = new GameObject("gp_hook_follow");
        _hookBone = hookGo.transform;
        _hookBone.SetParent(transform, false);
        _hookBone.localPosition = HookLocal;
        _hookBone.localRotation = Quaternion.identity;
        _dropBone = new GameObject("gp_drop_follow").transform;
        _dropBone.SetParent(transform, false);
        float hookZ = HookLocal.z + HookRingRadius;

        // Bone list: every bone of the animal's skins (saddle and body), then the root, then the hook follower. The
        // straps take the skin weights of the nearest saddle / body vertex, so they bend with the animal exactly as the
        // saddle and the hide under them do (T-009i, third try).
        var boneList = new List<Transform>();
        var bindList = new List<Matrix4x4>(); // bone bindpose * that skin's worldToLocal (world rest -> bone space)
        var donor = new SkinDonor();
        int donors = 0;
        string unreadable = "";
        foreach (SkinnedMeshRenderer s in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (s == null || s.sharedMesh == null || s.bones == null || s.bones.Length == 0 ||
                s.transform.IsChildOf(_visual.transform))
            {
                if (RuleLog.Due("AsksvinHarness.FollowSaddle:266", RuleLog.StatusSeconds))
                {
                    ModLog.Every("AsksvinHarness.FollowSaddle:266", RuleLog.StatusSeconds,
                        "AsksvinHarness.FollowSaddle: skips to the next item (continue) because s == null || " +
                            "s.sharedMesh == null || s.bones == null || s.bones.Length == 0 || " +
                            "s.transform.IsChildOf(_visual.transform) (line 266)");
                }

                continue;
            }

            int[] map = new int[s.bones.Length];
            Matrix4x4[] bp = s.sharedMesh.bindposes; // readable even when the vertices are not
            for (int b = 0; b < s.bones.Length; b++)
            {
                int at = boneList.IndexOf(s.bones[b]);
                if (at < 0 && s.bones[b] != null && b < bp.Length)
                {
                    boneList.Add(s.bones[b]);
                    bindList.Add(bp[b] * s.transform.worldToLocalMatrix);
                    at = boneList.Count - 1;
                }

                map[b] = Mathf.Max(0, at);
            }

            if (!s.sharedMesh.isReadable)
            {
                unreadable += s.name + " ";
                if (RuleLog.Due("AsksvinHarness.FollowSaddle:275", RuleLog.StatusSeconds))
                {
                    ModLog.Every("AsksvinHarness.FollowSaddle:275", RuleLog.StatusSeconds,
                        "AsksvinHarness.FollowSaddle: skips to the next item (continue) because " +
                            "!s.sharedMesh.isReadable (line 275)");
                }

                continue;
            }

            donor.Add(s.sharedMesh.vertices, s.sharedMesh.boneWeights, map, s.transform.localToWorldMatrix);
            donors++;
        }

        if (donors == 0 && DonorFile.Load())
        {
            // the game's meshes are not readable: the same vertices and weights, exported from the ripped Asksvin
            // (Data/AsksvinSkinDonor.txt in the bundle)
            int[] map = new int[DonorFile.Bones.Length];
            int missing = 0;
            for (int b = 0; b < map.Length; b++)
            {
                map[b] = -1;
                for (int k = 0; k < boneList.Count; k++)
                {
                    if (boneList[k] != null && boneList[k].name == DonorFile.Bones[b])
                    {
                        map[b] = k;
                        if (RuleLog.Due("AsksvinHarness.FollowSaddle:287", RuleLog.StatusSeconds))
                        {
                            ModLog.Every("AsksvinHarness.FollowSaddle:287", RuleLog.StatusSeconds,
                                "AsksvinHarness.FollowSaddle: leaves the loop / case (break) because boneList[k] != " +
                                    "null && boneList[k].name == DonorFile.Bones[b] (line 287)");
                        }

                        break;
                    }
                }

                if (map[b] < 0)
                {
                    missing++;
                    map[b] = 0;
                }
            }

            donor.Add(DonorFile.Points, DonorFile.Weights, map, transform.localToWorldMatrix);
            donors = missing == 0 ? 1 : 0;
            if (missing > 0)
            {
                ModLog.Warn("AsksvinHarness: " + missing +
                            " bones of the skin donor file are not on this Asksvin - the straps follow the saddle " +
                                "bone only");
            }
            else
            {
                unreadable += "(donor file used) ";
            }
        }

        int saddleIndex = boneList.IndexOf(bones[_saddleBone]);
        if (saddleIndex < 0)
        {
            boneList.Add(bones[_saddleBone]);
            bindList.Add(_saddle.sharedMesh.bindposes[_saddleBone] * _saddle.transform.worldToLocalMatrix);
            saddleIndex = boneList.Count - 1;
        }

        int rootIndex = boneList.Count, hookIndex = boneList.Count + 1, dropIndex = boneList.Count + 2;
        boneList.Add(transform);
        boneList.Add(_hookBone);
        boneList.Add(_dropBone);
        Transform[] allBones = boneList.ToArray();

        int skinned = 0, kept = 0, copied = 0;
        float far = 0f;
        foreach (MeshFilter mf in _visual.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh src = mf.sharedMesh;
            MeshRenderer mr = mf.GetComponent<MeshRenderer>();
            if (src == null || mr == null || !src.isReadable)
            {
                kept++;
                if (RuleLog.Due("AsksvinHarness.FollowSaddle:309", RuleLog.StatusSeconds))
                {
                    ModLog.Every("AsksvinHarness.FollowSaddle:309", RuleLog.StatusSeconds,
                        "AsksvinHarness.FollowSaddle: skips to the next item (continue) because src == null || mr == " +
                            "null || !src.isReadable (line 309)");
                }

                continue;
            }

            Matrix4x4 restWorld = mf.transform.localToWorldMatrix;
            Matrix4x4 toAnimal = transform.worldToLocalMatrix * restWorld;
            Mesh mesh = Instantiate(src);
            mesh.name = src.name + "_skinned";
            Vector3[] v = mesh.vertices;
            var w = new BoneWeight[v.Length];
            int tail = 0;
            float tailZ = float.MaxValue;
            for (int i = 0; i < v.Length; i++)
            {
                float z = toAnimal.MultiplyPoint3x4(v[i]).z;
                if (z < tailZ)
                {
                    tailZ = z;
                    tail = i;
                } // D-143: the rearmost vertex, the chain end at the cannon's ring

                float onSaddle = AsksvinTowRules.SaddleWeight(z, _front, _rear);
                if (onSaddle <= 0f)
                {
                    float onRing = 1f - AsksvinTowRules.SaddleWeight(z, _rear, hookZ);
                    w[i] = new BoneWeight
                    {
                        boneIndex0 = hookIndex, weight0 = onRing, boneIndex1 = dropIndex, weight1 = 1f - onRing
                    }; // spreader on the drop follower (D-143), chain to the cannon's ring
                    {
                        if (RuleLog.Due("AsksvinHarness.FollowSaddle:327", RuleLog.StatusSeconds))
                        {
                            ModLog.Every("AsksvinHarness.FollowSaddle:327", RuleLog.StatusSeconds,
                                $"AsksvinHarness.FollowSaddle: skips to the next item (continue) (line 327) - tick " +
                                    $"{System.Environment.TickCount}");
                        }

                        continue;
                    }
                }

                float dist;
                BoneWeight body;
                if (donors > 0 && donor.Nearest(restWorld.MultiplyPoint3x4(v[i]), out body, out dist))
                {
                    copied++;
                    far = Mathf.Max(far, dist);
                }
                else
                {
                    body = new BoneWeight { boneIndex0 = saddleIndex, weight0 = 1f };
                }

                w[i] = SkinDonor.Blend(body, onSaddle,
                    // straps on the hide's own weights, the traces fading to the drop follower towards the spreader
                    // (D-143)
                    dropIndex);
            }

            mesh.boneWeights = w;
            var bind = new Matrix4x4[allBones.Length];
            for (int b = 0; b < bindList.Count; b++)
            {
                bind[b] = bindList[b] * restWorld;
            }

            bind[rootIndex] = transform.worldToLocalMatrix * restWorld;
            bind[hookIndex] = _hookBone.worldToLocalMatrix * restWorld;
            bind[dropIndex] = _dropBone.worldToLocalMatrix * restWorld;
            mesh.bindposes = bind;
            Material[] mats = mr.sharedMaterials;
            GameObject go = mf.gameObject;
            DestroyImmediate(mr);
            DestroyImmediate(mf);
            SkinnedMeshRenderer smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.sharedMaterials = mats;
            smr.bones = allBones;
            smr.rootBone = transform;
            smr.quality = SkinQuality.Bone4;
            smr.updateWhenOffscreen = true;
            _tails.Add(new KeyValuePair<SkinnedMeshRenderer, int>(smr, tail));
            skinned++;
        }

        ModLog.Info("AsksvinHarness: " + name + " harness skinned: " + skinned + " meshes (" + kept + " kept rigid), " +
                    allBones.Length + " bones from " + donors + " animal skins"
                    + (unreadable.Length > 0 ? " (not readable: " + unreadable.Trim() + ")" : "") + ", " + copied +
                    " strap vertices took the weights of the nearest saddle/hide vertex (farthest "
                    + far.ToString("0.000") + " m), fallback bone " + bones[_saddleBone].name + "; " + SkinReport());
    }

    private GameObject MakeVisual()
    {
        if (RuleLog.Due("AsksvinHarness.MakeVisual", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.MakeVisual", RuleLog.StatusSeconds,
                $"AsksvinHarness.MakeVisual - tick {System.Environment.TickCount}");
        }

        Transform model = Model();
        if (model == null)
        {
            if (RuleLog.Due("AsksvinHarness.MakeVisual:365", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarness.MakeVisual:365", RuleLog.StatusSeconds,
                    $"AsksvinHarness.MakeVisual: returns null because model == null (line 365) - " +
                        $"model={RuleLog.Shown(model)}");
            }

            return null;
        }

        GameObject v = Instantiate(model.gameObject, transform);
        v.name = VisualName;
        v.transform.localPosition = model.localPosition;
        v.transform.localRotation = model.localRotation;
        v.transform.localScale = Vector3.one;
        foreach (Collider c in v.GetComponentsInChildren<Collider>(true))
        {
            Destroy(c);
        }

        foreach (Transform t in v.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = gameObject.layer;
        }

        GameObject makeVisual = v;
        if (RuleLog.Due("AsksvinHarness.MakeVisual:373", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.MakeVisual:373", RuleLog.StatusSeconds,
                $"AsksvinHarness.MakeVisual: returns {makeVisual} (line 373)");
        }

        return makeVisual;
    }

    private static Transform Model()
    {
        if (RuleLog.Due("AsksvinHarness.Model", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.Model", RuleLog.StatusSeconds,
                $"AsksvinHarness.Model - tick {System.Environment.TickCount}");
        }

        GameObject source = Plugin.Bundle != null
            ? Plugin.Bundle.LoadAsset<GameObject>(GunPowderedPrefabs.AsksvinHarness)
            : null;
        Transform modelResult = source != null ? source.transform.Find("model") : null;
        if (RuleLog.Due("AsksvinHarness.Model:380", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.Model:380", RuleLog.StatusSeconds,
                $"AsksvinHarness.Model: returns {modelResult} (line 380)");
        }

        return modelResult;
    }

    private static Transform Find(Transform root, string name)
    {
        if (RuleLog.Due("AsksvinHarness.Find", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.Find", RuleLog.StatusSeconds,
                $"AsksvinHarness.Find(root={RuleLog.Shown(root)}, name={RuleLog.Shown(name)})");
        }

        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name)
            {
                if (RuleLog.Due("AsksvinHarness.Find:1", RuleLog.StatusSeconds))
                {
                    ModLog.Every("AsksvinHarness.Find:1", RuleLog.StatusSeconds,
                        $"AsksvinHarness.Find: returns {RuleLog.Shown(t)} because t.name == name");
                }

                return t;
            }
        }

        if (RuleLog.Due("AsksvinHarness.Find:387", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarness.Find:387", RuleLog.StatusSeconds,
                $"AsksvinHarness.Find: returns null (line 387) - root={RuleLog.Shown(root)}, " +
                    $"name={RuleLog.Shown(name)}");
        }

        return null;
    }
}
