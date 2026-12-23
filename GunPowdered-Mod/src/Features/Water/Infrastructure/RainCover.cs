// RainCover.cs - is there a roof over a rain barrel

using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Water.Infrastructure;

/// <summary>
///     Looks straight up from a barrel. Expected outcome: true when anything but the barrel itself is in the way.
/// </summary>
internal static class RainCover
{
    // A roof, a floor or the terrain within 20 m straight above blocks the rain (D-010). The barrel's own colliders do
    // not count.
    internal static bool IsCovered(Transform barrel)
    {
        if (RuleLog.Due("RainCover.IsCovered", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainCover.IsCovered", RuleLog.StatusSeconds,
                $"RainCover.IsCovered - tick {System.Environment.TickCount}");
        }

        Vector3 from = barrel.position + Vector3.up * 1.2f;
        RaycastHit[] hits = Physics.RaycastAll(from, Vector3.up, 20f, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in hits)
        {
            if (h.collider != null && !h.collider.transform.IsChildOf(barrel))
            {
                if (RuleLog.Due("RainCover.IsCovered:77", RuleLog.StatusSeconds))
                {
                    ModLog.Every("RainCover.IsCovered:77", RuleLog.StatusSeconds,
                        "RainCover.IsCovered: returns true because h.collider != null && " +
                            "!h.collider.transform.IsChildOf(transform) (line 77)");
                }

                return true;
            }
        }

        if (RuleLog.Due("RainCover.IsCovered:78", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainCover.IsCovered:78", RuleLog.StatusSeconds,
                $"RainCover.IsCovered: returns false (line 78) - tick {System.Environment.TickCount}");
        }

        return false;
    }
}
