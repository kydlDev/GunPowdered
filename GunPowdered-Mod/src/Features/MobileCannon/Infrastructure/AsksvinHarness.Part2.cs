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
