// ThrowArcLook.cs - the dashed texture of the drawn throw

using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Grenades.Domain;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.Rendering;

namespace GunPowdered.Features.Grenades.Infrastructure;

/// <summary>
///     Draws the dash pattern of the arc in code. Expected outcome: a small texture that repeats along the line.
/// </summary>
internal static class ThrowArcLook
{
    private const int DashPixels = 8;
    private const int DashOnPixels = 5;

    // white dashes on a clear background; the line tiles it once per metre-ish (width-relative tiling)
    internal static Texture2D DashTexture()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ThrowArcLook.DashTexture - tick {System.Environment.TickCount}");
        }

        var tex = new Texture2D(8, 1, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        for (int x = 0; x < DashPixels; x++)
        {
            tex.SetPixel(x, 0, x < DashOnPixels ? Color.white : Color.clear);
        }

        tex.Apply();
        Texture2D dashTexture = tex;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ThrowArcLook.DashTexture: returns {dashTexture} (line 78)");
        }

        return dashTexture;
    }

    /// <summary>The material of a drawn line: with dashes (the arc) or plain (the ring).</summary>
    internal static Material LineMaterial(bool dashed)
    {
        var material = new Material(Shader.Find("Sprites/Default"));
        if (dashed)
        {
            material.mainTexture = DashTexture();
        }

        ModLog.Verbose($"ThrowArcLook.LineMaterial: made, dashed {dashed}");
        return material;
    }
}
