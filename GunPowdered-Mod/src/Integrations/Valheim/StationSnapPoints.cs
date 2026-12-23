// StationSnapPoints.cs - Builds the placement shape of a batch station or an extension piece (D-140, user ...

using System.Collections.Generic;
using System.Linq;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.Valheim;

/// <summary>
///     Builds the placement shape of a batch station or an extension piece (D-140, user 2026-11-20): snap points at
///     ground level in the middle of each side of the bundle model (StationPlacementRules.SideSnapPoints) so the pieces
///     glue side by side only, and the game's "no clipping" test, so they touch but never overlap. Snap points left
///     over from the vanilla placeholder (chest / workbench) are removed first. Also measures a piece's footprint in
///     its own space.
/// </summary>
internal static class StationSnapPoints
{
    private const int Coordinates = 2;
    private const int BoxCorners = 8;

    internal const string SnapTag = "snappoint", NamePrefix = "gp_snap_";
    private const string BundleModelChild = "gp_model"; // BundleVisuals' name for the bundle model
    private static readonly string[] Sides = { "left", "right", "back", "front" };

    /// <summary>
    ///     Gives a station / extension prefab its side snap points and the no-clipping test. Expected outcome: 4 snap
    ///     points, m_noClipping on; nothing when the prefab has no piece.
    /// </summary>
    internal static void Configure(GameObject prefab)
    {
        Piece piece = prefab != null ? prefab.GetComponent<Piece>() : null;
        if (piece == null)
        {
            ModLog.Warn("StationSnapPoints.Configure: no Piece on " + (prefab != null ? prefab.name : "null") +
                        " - no snap points");
            return;
        }

        int removed = 0;
        for (int i = prefab.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = prefab.transform.GetChild(i);
            if (child.CompareTag(SnapTag))
            {
                Object.DestroyImmediate(child.gameObject);
                removed++;
            }
        }

        Bounds foot = Footprint(prefab);
        float[] p = StationPlacementRules.SideSnapPoints(foot.min.x, foot.max.x, foot.min.z, foot.max.z);
        for (int i = 0; i < Sides.Length; i++)
        {
            var go = new GameObject(NamePrefix + Sides[i]) { tag = SnapTag, layer = prefab.layer };
            go.transform.SetParent(prefab.transform, false);
            go.transform.localPosition = new Vector3(p[i * Coordinates], 0f, p[i * Coordinates + 1]);
            go.SetActive(false); // like the game's own snap points: found by tag, never drawn
        }

        piece.m_noClipping = true;
        ModLog.Verbose(
            $"StationSnapPoints.Configure({prefab.name}): {removed} placeholder snap point(s) removed, 4 side points " +
                $"on footprint x {foot.min.x:0.00}..{foot.max.x:0.00}, z {foot.min.z:0.00}..{foot.max.z:0.00}, no " +
                $"clipping");
    }

    /// <summary>
    ///     The footprint of a piece in its own space: the bounds of its bundle model's meshes ("gp_model"; the 'fire'
    ///     part left out). Only the bundle model counts: a placed Powder Mill also carries the workbench placeholder's
    ///     20 m range ring (segments made at run time), which made a placed mill measure 40 x 40 m (found by the
    ///     station-placement lab test, 2026-11-20). Expected outcome: a zero box at the origin when the piece has no
    ///     visible mesh.
    /// </summary>
    internal static Bounds Footprint(GameObject root)
    {
        Matrix4x4 toRoot = root.transform.worldToLocalMatrix;
        Transform model = root.transform.Find(BundleModelChild);
        MeshFilter[] shown = (model != null ? model : root.transform).GetComponentsInChildren<MeshFilter>(true)
            .Where(IsShown).ToArray();
        Vector3[] corners = shown.SelectMany(mf => Corners(mf, toRoot)).ToArray();
        var bounds = new Bounds(corners.FirstOrDefault(), Vector3.zero);
        foreach (Vector3 corner in corners)
        {
            bounds.Encapsulate(corner);
        }

        ModLog.Verbose($"StationSnapPoints.Footprint: {root.name}, {shown.Length} meshes, returns {bounds}");
        return bounds;
    }

    private static bool IsShown(MeshFilter mf)
    {
        Renderer r = mf.GetComponent<Renderer>();
        bool shown = mf.sharedMesh != null && r != null && r.enabled && mf.name != "fire";
        ModLog.Verbose($"StationSnapPoints.IsShown: {mf.name}, returns {shown}");
        return shown;
    }

    // the eight corners of the mesh's box, seen from the station
    private static IEnumerable<Vector3> Corners(MeshFilter mf, Matrix4x4 toRoot)
    {
        Bounds b = mf.sharedMesh.bounds;
        Matrix4x4 m = toRoot * mf.transform.localToWorldMatrix;
        ModLog.Verbose($"StationSnapPoints.Corners: {mf.name}, box {b}");
        return Enumerable.Range(0, BoxCorners).Select(c => m.MultiplyPoint3x4(new Vector3(
            (c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z)));
    }
}
