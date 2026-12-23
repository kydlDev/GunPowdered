// ModelChecks.cs - is a prefab's model whole

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Bootstrap;
using GunPowdered.Testing.TestHooks;
using GunPowdered.Bootstrap;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Grenades.Infrastructure;
using GunPowdered.Features.Gunpowder.Infrastructure;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;

namespace GunPowdered.Testing;

/// <summary>
///     Looks for missing meshes, materials and icons. Expected outcome: an empty list for a whole model.
/// </summary>
internal static class ModelChecks
{
    /// <summary>
    ///     The game's navmesh builder needs readable meshes on pieces ("does not allow read access" errors, GameProbe
    ///     2026-11-18).
    /// </summary>
    internal static List<string> ModelFaults(GameObject go)
    {
        var bad = new List<string>();
        Transform model = go != null ? WorldModel(go.transform) : null;
        Renderer[] renderers = model != null
            ? model.GetComponentsInChildren<Renderer>(true)
            : Array.Empty<Renderer>();
        if (renderers.Length == 0)
        {
            bad.Add(" has no bundle model to draw (prefab " + (go != null) + ", gp_model " + (model != null) + ")");
        }
        else
        {
            bad.AddRange(renderers.Where(r => r.sharedMaterials.Any(IsBroken)).Select(r => "/" + r.name
                + " bad shader"));
            bad.AddRange(model.GetComponentsInChildren<MeshFilter>(true)
                .Where(mf => mf.sharedMesh != null && !mf.sharedMesh.isReadable)
                .Select(mf => "/" + mf.name + " mesh not readable"));
            if (HasNoIcon(go.GetComponent<ItemDrop>()))
            {
                bad.Add(" no icon");
            }
        }

        ModLog.Verbose($"ModelChecks.ModelFaults: {(go != null ? go.name : "no prefab")}, returns {bad.Count}");
        return bad;
    }

    private static bool IsBroken(Material m)
    {
        bool broken = m == null || m.shader == null || m.shader.name.Contains("InternalErrorShader");
        ModLog.Verbose($"ModelChecks.IsBroken: returns {broken}");
        return broken;
    }

    private static bool HasNoIcon(ItemDrop drop)
    {
        Sprite[] icons = drop != null ? drop.m_itemData.m_shared.m_icons : null;
        bool none = drop != null && (icons == null || icons.Length == 0 || icons[0] == null);
        ModLog.Verbose($"ModelChecks.HasNoIcon: an item {drop != null}, returns {none}");
        return none;
    }

    // the prefab's own bundle model: a direct child gp_model, or one a feature moved under a pivot of its own (the
    // Cannon Stock turns its look on "pivot", D-052; run cannonA showed the root-only lookup failing for it). The hand
    // copy under "attach" does not count as the world model.
    private static Transform WorldModel(Transform root)
    {
        Transform model = root.Find("gp_model") ?? root.Cast<Transform>().Where(child => child.name != "attach")
            .Select(child => child.Find("gp_model")).FirstOrDefault(nested => nested != null);
        ModLog.Verbose($"ModelChecks.WorldModel: {root.name}, found {model != null}");
        return model;
    }
}
