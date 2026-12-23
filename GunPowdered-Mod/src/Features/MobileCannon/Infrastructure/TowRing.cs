// TowRing.cs - how far the harnessed animals are from a cannon's tow ring

using System.Text;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     Measures from the tow ring. Expected outcome: metres to the nearer of an animal's hook and body.
/// </summary>
internal static class TowRing
{
    /// <summary>The nearer of the harness hook and the animal's middle.</summary>
    internal static float Distance(Transform ring, Transform animal)
    {
        float hook = Vector3.Distance(ring.position, animal.TransformPoint(AsksvinHarness.HookLocal));
        float body = Vector3.Distance(ring.position, animal.position);
        ModLog.Verbose($"TowRing.Distance: {animal.name}, hook {hook:0.0} m, body {body:0.0} m");
        return Mathf.Min(hook, body);
    }

    /// <summary>
    ///     Diagnostics for a refused hitch: every Asksvin loaded here with its harness / tame / dead state and its hook
    ///     and body distance from the tow ring.
    /// </summary>
    internal static string Candidates(Transform ring, bool heldByHand)
    {
        var sb = new StringBuilder($"ring at {(ring != null ? ring.position.ToString("0.0") : "?")}, cart held " +
                                   heldByHand);
        foreach (Character c in Character.GetAllCharacters())
        {
            AsksvinHarness h = c != null ? c.GetComponent<AsksvinHarness>() : null;
            if (h != null && ring != null)
            {
                sb.Append($"; {c.name} harnessed {h.Harnessed} tamed {c.IsTamed()} dead {c.IsDead()} distance " +
                          $"{Distance(ring, c.transform):0.0} m up {c.transform.up.y:0.00}");
            }
        }

        string candidates = sb.ToString();
        ModLog.Verbose($"TowRing.Candidates: returns {candidates.Length} characters");
        return candidates;
    }
}
