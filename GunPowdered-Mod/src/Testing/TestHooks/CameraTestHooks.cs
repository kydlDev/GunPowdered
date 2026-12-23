// CameraTestHooks.cs - D-175 (a19terrain-1, visual-dynamite-kneel shot "dynamite-kneel-front"): since D-174 ...

// kydl:read-only-observer - test-only: reads where the player is in the picture camera's view; changes nothing

using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     D-175 (a19terrain-1, visual-dynamite-kneel shot "dynamite-kneel-front"): since D-174 the player walks to where
///     the stick goes, and a free camera placed before the walk ended up in front of the player's new spot - the
///     picture showed empty grass and the test stayed green. A picture step now first asks this hook whether the player
///     is in the picture camera's view (the free camera "gp_freecam" if it exists, else the game camera).
/// </summary>
internal static class CameraTestHooks
{
    private const float Margin = 0.05f;

    /// <summary>
    ///     Expected outcome: "player in view (x X, y Y, D m away, gp_freecam)" - the player's chest inside the picture
    ///     with a 5 % margin, in front of the camera. Otherwise "player NOT in view (...)" with the same numbers, or
    ///     "no player or camera".
    /// </summary>
    [TestHook("GunPowdered.freeCamSees")]
    private static string Sees()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CameraTestHooks.Sees()");
        }

        Player p = Player.m_localPlayer;
        var free = GameObject.Find("gp_freecam");
        Camera cam = free != null ? free.GetComponent<Camera>() : Camera.main;
        if (p == null || cam == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CameraTestHooks.Sees: returns \"no player or camera\" because p == null || cam == null (line 28)");
            }

            return "no player or camera";
        }

        Vector3 chest = p.transform.position + Vector3.up * 1.0f;
        Vector3 v = cam.WorldToViewportPoint(chest);
        var middle = new Vector2(Mathf.Abs(v.x - 0.5f), Mathf.Abs(v.y - 0.5f));
        bool inView = v.z > 0f && Mathf.Max(middle.x, middle.y) <= 0.5f - Margin;
        string r = (inView ? "player in view" : "player NOT in view") + " (x " + v.x.ToString("0.00") + ", y " +
                   v.y.ToString("0.00") + ", " + v.z.ToString("0.0") + " m away, " + cam.name + ")";
        ModLog.Info("CameraTestHooks: " + r + " - camera at " + cam.transform.position.ToString("0.0") +
                    ", player at " + p.transform.position.ToString("0.0"));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CameraTestHooks.Sees: returns " + r + " (line 34)");
        }

        return r;
    }
}
