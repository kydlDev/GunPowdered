// CannonAimLine.cs - the line renderer of the cannon's flight arc

using System.Collections.Generic;
using System.Globalization;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Grenades.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     Makes the drawn flight arc. Expected outcome: one line object that survives a change of scene.
/// </summary>
internal static class CannonAimLine
{
    private const float LineEndShare = 0.4f;
    private const int RoundCapVertices = 2;
    private const float LineWidth = 0.035f;

    internal static LineRenderer MakeLine()
    {
        if (RuleLog.Due("CannonAimLine.MakeLine", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonAimLine.MakeLine", RuleLog.StatusSeconds,
                $"CannonAimLine.MakeLine - tick {System.Environment.TickCount}");
        }

        var go = new GameObject("GP_CannonAimLine");
        Object.DontDestroyOnLoad(go);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        lr.startWidth = LineWidth;
        lr.endWidth = LineWidth * LineEndShare;
        lr.startColor = new Color(1f, 0.75f, 0.3f, 0.9f);
        lr.endColor = new Color(1f, 0.55f, 0.2f, 0.2f);
        lr.useWorldSpace = true;
        lr.numCapVertices = RoundCapVertices;
        lr.enabled = false;
        LineRenderer makeLine = lr;
        if (RuleLog.Due("CannonAimLine.MakeLine:174", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonAimLine.MakeLine:174", RuleLog.StatusSeconds,
                $"CannonAimLine.MakeLine: returns {makeLine} (line 174)");
        }

        return makeLine;
    }
}
